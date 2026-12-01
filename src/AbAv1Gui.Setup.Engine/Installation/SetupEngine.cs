using System.Runtime.Versioning;
using System.Text.Json;
using AbAv1Gui.Setup.Engine.Packaging;
using AbAv1Gui.Setup.Engine.Windows;

namespace AbAv1Gui.Setup.Engine.Installation;

public enum SetupStage { Extracting, ClosingApp, Committing, Registering, Removing, Verifying }

/// <summary>Progreso real del motor (bytes y ficheros procesados); la UI solo lo pinta.</summary>
public sealed record SetupProgress(SetupStage Stage, long Done, long Total, int Files, int TotalFiles);

/// <summary>Resultado de las comprobaciones previas: dónde se instala y qué hay.</summary>
public sealed record Preflight(string Directory, ExistingInstall? Existing, long RequiredBytes, long AvailableBytes, bool AppRunning);

/// <summary>
/// Motor de instalación, actualización y desinstalación por usuario.
/// <para>
/// Instalar y actualizar son la misma operación transaccional: (1) se extrae y
/// verifica todo en <c>.abav1-setup\staging</c> dentro de la carpeta destino (mismo
/// volumen: los movimientos son atómicos); (2) se escribe un diario; (3) cada
/// fichero existente se mueve a <c>.abav1-setup\backup</c> y el nuevo ocupa su lugar;
/// (4) registro y accesos directos. Cualquier fallo deshace (3) y (4) con el
/// diario; si el proceso muere, la siguiente ejecución lo deshace al empezar.
/// </para>
/// Solo se tocan rutas del manifest o del <see cref="InstallRecord"/>: los datos del
/// usuario (%APPDATA%\AB-AV1-GUI) y cualquier fichero ajeno quedan intactos.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class SetupEngine(PackageReader? package, SetupEnvironment env, SetupLog log)
{
    private const long SpaceMargin = 32L * 1024 * 1024;
    private static readonly string[] InstallerFiles =
    [
        $"{Product.UninstallDirectory}/{Product.RecordName}",
        $"{Product.UninstallDirectory}/{Product.UninstallerName}",
    ];

    /// <summary>Espacio libre de la unidad de una ruta (sustituible en tests).</summary>
    internal Func<string, long> FreeSpace { get; init; } = path => new DriveInfo(Path.GetPathRoot(path)!).AvailableFreeSpace;

    /// <summary>Gancho de tests: se invoca tras cada paso del commit (para inyectar fallos).</summary>
    internal Action<int>? AfterCommitStep { get; init; }

    private PackageReader Package => package ?? throw new SetupException(SetupExitCode.CorruptPackage,
        "Este ejecutable no contiene ningún paquete de instalación.");

    public ExistingInstall? DetectExisting() => WindowsRegistry.Detect(env);

    public Preflight Prepare(string? requestedDirectory)
    {
        var manifest = Package.Manifest;
        var existing = DetectExisting();
        var directory = SafePath.NormalizeInstallDirectory(
            requestedDirectory ?? existing?.Directory ?? Product.DefaultInstallDirectory);

        if (existing is not null &&
            !directory.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(existing.Directory)), StringComparison.OrdinalIgnoreCase))
            throw new SetupException(SetupExitCode.AlreadyInstalled,
                $"AB-AV1 GUI {existing.Version} ya está instalado en {existing.Directory}. " +
                "Las actualizaciones se instalan en esa carpeta; desinstálalo antes para cambiar de ubicación.");

        if (File.Exists(directory))
            throw new SetupException(SetupExitCode.InvalidArguments, $"La ruta de instalación es un fichero: {directory}");
        if (Directory.Exists(directory))
        {
            SafePath.EnsureNoReparsePoints(directory, Path.Combine(directory, Product.ExeName));
            // Nunca mezclar con ficheros ajenos: carpeta vacía, una instalación anterior o una copia de la app.
            var ours = existing is not null || File.Exists(Path.Combine(directory, Product.ExeName)) ||
                       File.Exists(InstallRecord.PathIn(directory));
            if (!ours && Directory.EnumerateFileSystemEntries(directory).Any())
                throw new SetupException(SetupExitCode.InvalidArguments,
                    $"La carpeta {directory} no está vacía y no contiene AB-AV1 GUI. Elige una carpeta vacía.");
        }

        var required = manifest.TotalSize + Package.HostLength;
        var available = FreeSpace(directory);
        if (available < required + SpaceMargin)
            throw new SetupException(SetupExitCode.InsufficientSpace,
                $"Espacio insuficiente: se necesitan {Megabytes(required + SpaceMargin)} MB y hay {Megabytes(available)} MB libres.");

        ProbeWritable(directory);
        var running = Directory.Exists(directory) && AppProcesses.AnyRunningIn(directory);
        log.Info($"Preparado: {directory} (anterior: {existing?.Version ?? "ninguna"}{(existing?.IsLegacyInno == true ? ", Inno Setup" : "")}), " +
                 $"necesario {required:N0} B, libre {available:N0} B, app en ejecución: {running}.");
        return new Preflight(directory, existing, required, available, running);
    }

    public void Install(Preflight preflight, bool desktopShortcut, IProgress<SetupProgress>? progress, CancellationToken ct)
    {
        var manifest = Package.Manifest;
        var directory = preflight.Directory;
        var work = Path.Combine(directory, Product.WorkDirectory);
        var staging = Path.Combine(work, "staging");
        log.Info($"Instalando {manifest.Version} ({manifest.Rid}) en {directory}; escritorio: {desktopShortcut}.");

        RecoverPending(directory);
        var createdDirectory = !Directory.Exists(directory);
        Directory.CreateDirectory(directory);
        SafePath.EnsureNoReparsePoints(directory, Path.Combine(directory, Product.ExeName));

        // 1. Extracción verificada (cancelable: todavía no se ha tocado nada).
        try
        {
            ResetWorkDirectory(work);
            Extract(staging, progress, ct);
            var record = new InstallRecord(1, manifest.Version, manifest.Rid, desktopShortcut, DateTimeOffset.Now,
                manifest.Files.Select(f => f.Path).ToArray());
            var recordPath = SafePath.Combine(staging, InstallerFiles[0]);
            Directory.CreateDirectory(Path.GetDirectoryName(recordPath)!);
            File.WriteAllBytes(recordPath, JsonSerializer.SerializeToUtf8Bytes(record, SetupJson.Default.InstallRecord));
            Package.CopyHost(SafePath.Combine(staging, InstallerFiles[1]));

            progress?.Report(new SetupProgress(SetupStage.ClosingApp, 0, 0, 0, 0));
            AppProcesses.CloseIn(directory, log);
        }
        catch (Exception ex)
        {
            log.Error($"Fallo antes de modificar la instalación: {ex}");
            TryDeleteDirectory(work);
            if (createdDirectory) DeleteIfEmpty(directory);
            throw Wrap(ex, preflight.Existing is not null, rolledBack: true);
        }

        // 2. Diario y commit (no cancelable: a partir de aquí o todo o nada).
        var journal = BuildJournal(directory, preflight.Existing, createdDirectory);
        WriteJournal(work, journal);
        var committed = 0;
        try
        {
            foreach (var entry in journal.Entries)
            {
                var target = SafePath.Combine(directory, entry.Path);
                SafePath.EnsureNoReparsePoints(directory, target);
                if (File.Exists(target)) MoveFile(target, SafePath.Combine(Path.Combine(work, "backup"), entry.Path));
                var staged = SafePath.Combine(staging, entry.Path);
                if (File.Exists(staged)) MoveFile(staged, target);
                AfterCommitStep?.Invoke(committed++);
                progress?.Report(new SetupProgress(SetupStage.Committing, committed, journal.Entries.Count, committed, journal.Entries.Count));
            }

            progress?.Report(new SetupProgress(SetupStage.Registering, 0, 1, 0, 0));
            WindowsRegistry.WriteUninstallEntry(env, directory, manifest.Version, manifest.TotalSize + Package.HostLength);
            if (preflight.Existing?.IsLegacyInno == true)
            {
                WindowsRegistry.DeleteKey(env.LegacyKeyPath);
                log.Info("Entrada de Inno Setup retirada: la instalación queda migrada.");
            }
            var exe = Path.Combine(directory, Product.ExeName);
            Shortcuts.Create(env.StartMenuShortcut, exe, directory, Product.DisplayName);
            if (desktopShortcut) Shortcuts.Create(env.DesktopShortcut, exe, directory, Product.DisplayName);
            else File.Delete(env.DesktopShortcut);
            File.Delete(Path.Combine(env.ProgramsDirectory, Product.LegacyShortcutName));
            File.Delete(Path.Combine(env.DesktopDirectory, Product.LegacyShortcutName));

            foreach (var file in manifest.Files)
            {
                var info = new FileInfo(SafePath.Combine(directory, file.Path));
                if (!info.Exists || info.Length != file.Size)
                    throw new SetupException(SetupExitCode.UpdateFailed, $"Comprobación final fallida: {file.Path}");
            }
        }
        catch (Exception ex) when (ex is not SimulatedCrash)
        {
            log.Error($"Fallo durante el commit (paso {committed}): {ex}");
            var restored = Rollback(directory, journal);
            throw Wrap(ex, preflight.Existing is not null, restored);
        }

        // 3. Punto de no retorno: sin diario ya no hay nada que deshacer.
        File.Delete(JournalPath(work));
        TryDeleteDirectory(work);
        foreach (var stale in journal.Entries.Where(e => !manifest.Files.Any(f => f.Path.Equals(e.Path, StringComparison.OrdinalIgnoreCase)) &&
                                                         !InstallerFiles.Contains(e.Path)))
            RemoveEmptyParents(directory, SafePath.Combine(directory, stale.Path));
        log.Info($"Instalación de {manifest.Version} completada.");
    }

    /// <summary>Comprueba el paquete completo (modo /VERIFY).</summary>
    public void Verify(IProgress<SetupProgress>? progress, CancellationToken ct)
    {
        var total = Package.Manifest.TotalSize;
        long done = 0;
        Package.VerifyAll(bytes =>
        {
            var now = Interlocked.Add(ref done, bytes);
            progress?.Report(new SetupProgress(SetupStage.Verifying, now, total, 0, Package.Manifest.Files.Count));
        }, ct);
        log.Info($"Paquete verificado: {Package.Manifest.Files.Count} ficheros, SHA-256 correctos.");
    }

    /// <summary>
    /// Desinstala la instalación registrada. <paramref name="uninstallerParking"/> es
    /// dónde mover el desinstalador original (en ejecución, no se puede borrar pero sí mover).
    /// </summary>
    public void Uninstall(string? requestedDirectory, string? uninstallerParking, IProgress<SetupProgress>? progress, CancellationToken ct)
    {
        var existing = DetectExisting();
        if (existing is null || existing.IsLegacyInno)
            throw new SetupException(SetupExitCode.NotInstalled, "AB-AV1 GUI no está instalado con este instalador.");
        var directory = SafePath.NormalizeInstallDirectory(existing.Directory);
        if (requestedDirectory is not null &&
            !SafePath.NormalizeInstallDirectory(requestedDirectory).Equals(directory, StringComparison.OrdinalIgnoreCase))
            throw new SetupException(SetupExitCode.NotInstalled, $"La carpeta indicada no es la instalación registrada ({directory}).");
        log.Info($"Desinstalando {existing.Version} de {directory}.");

        var failures = new List<string>();
        InstallRecord? record = null;
        if (Directory.Exists(directory))
        {
            RecoverPending(directory);
            SafePath.EnsureNoReparsePoints(directory, Path.Combine(directory, Product.ExeName));
            record = InstallRecord.TryRead(directory, log);
            progress?.Report(new SetupProgress(SetupStage.ClosingApp, 0, 0, 0, 0));
            AppProcesses.CloseIn(directory, log);

            if (record is not null)
            {
                var files = record.Files.Concat(InstallerFiles).ToArray();
                for (var i = 0; i < files.Length; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var target = SafePath.Combine(directory, files[i]);
                        SafePath.EnsureNoReparsePoints(directory, target);
                        if (File.Exists(target))
                        {
                            if (files[i] == InstallerFiles[1] && uninstallerParking is not null)
                                File.Move(target, uninstallerParking, overwrite: true);
                            else
                                DeleteFile(target);
                        }
                        RemoveEmptyParents(directory, target);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SetupException)
                    {
                        failures.Add($"{files[i]}: {ex.Message}");
                    }
                    progress?.Report(new SetupProgress(SetupStage.Removing, i + 1, files.Length, i + 1, files.Length));
                }
                TryDeleteDirectory(Path.Combine(directory, Product.WorkDirectory));
                DeleteIfEmpty(directory);
            }
            else
            {
                log.Warn("Sin install.json válido: no se borra ningún fichero (no se puede saber cuáles son de AB-AV1 GUI).");
            }
        }

        foreach (var shortcut in new[] { env.StartMenuShortcut, env.DesktopShortcut })
            TryDeleteFile(shortcut);
        WindowsRegistry.RemoveRunValueIfInside(env, directory, log);

        if (failures.Count > 0)
        {
            foreach (var failure in failures) log.Error($"No se pudo eliminar {failure}");
            throw new SetupException(SetupExitCode.UninstallFailed,
                $"No se pudieron eliminar {failures.Count} ficheros (¿en uso?). Cierra AB-AV1 GUI y repite la desinstalación.\n" +
                string.Join('\n', failures.Take(5)));
        }
        WindowsRegistry.DeleteKey(env.UninstallKeyPath);
        if (record is null && Directory.Exists(directory))
            throw new SetupException(SetupExitCode.UninstallFailed,
                $"La instalación estaba dañada: se retiró del sistema, pero los ficheros de {directory} deben borrarse a mano.");
        log.Info("Desinstalación completada. Los datos de usuario se conservan en " + Product.UserDataDirectory);
    }

    /// <summary>Deshace un commit interrumpido por un cierre inesperado (si lo hay) y limpia restos.</summary>
    public void RecoverPending(string directory)
    {
        var work = Path.Combine(directory, Product.WorkDirectory);
        if (!Directory.Exists(work)) return;
        var journalPath = JournalPath(work);
        if (File.Exists(journalPath))
        {
            log.Warn("Se encontró una instalación interrumpida: restaurando el estado anterior.");
            InstallJournal? journal = null;
            try { journal = JsonSerializer.Deserialize(File.ReadAllBytes(journalPath), SetupJson.Default.InstallJournal); }
            catch (JsonException ex) { log.Error($"Diario ilegible: {ex.Message}"); }
            if (journal is null || !Rollback(directory, journal))
                throw new SetupException(SetupExitCode.UpdateFailed,
                    $"No se pudo recuperar una instalación interrumpida en {directory}. Revisa el log; la copia de seguridad sigue en {work}.");
            return;
        }
        TryDeleteDirectory(work);
    }

    private InstallJournal BuildJournal(string directory, ExistingInstall? existing, bool createdDirectory)
    {
        var newPaths = Package.Manifest.Files.Select(f => f.Path).Concat(InstallerFiles).ToList();
        var known = new HashSet<string>(newPaths, StringComparer.OrdinalIgnoreCase);
        var stale = new List<string>();
        if (InstallRecord.TryRead(directory, log) is { } previous)
            stale.AddRange(previous.Files.Where(f => !known.Contains(f)));
        if (existing?.IsLegacyInno == true)
            stale.AddRange(Directory.EnumerateFiles(directory, "unins*.*")
                .Select(Path.GetFileName)
                .OfType<string>()
                .Where(name => System.Text.RegularExpressions.Regex.IsMatch(name, @"^unins\d{3}\.(exe|dat|msg)$",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase)));

        var entries = newPaths.Select(p => new JournalEntry(p, File.Exists(SafePath.Combine(directory, p))))
            .Concat(stale.Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(p => File.Exists(SafePath.Combine(directory, p)))
                .Select(p => new JournalEntry(p, true)))
            .ToList();

        var shortcutDirectory = Path.Combine(directory, Product.WorkDirectory, "shortcuts");
        Directory.CreateDirectory(shortcutDirectory);
        var backedUp = new List<string>();
        var absent = new List<string>();
        var shortcuts = AllShortcuts();
        for (var i = 0; i < shortcuts.Length; i++)
        {
            if (File.Exists(shortcuts[i]))
            {
                File.Copy(shortcuts[i], Path.Combine(shortcutDirectory, $"{i}.lnk"), overwrite: true);
                backedUp.Add(shortcuts[i]);
            }
            else absent.Add(shortcuts[i]);
        }

        return new InstallJournal(1, createdDirectory, entries,
            WindowsRegistry.Snapshot(env.UninstallKeyPath), WindowsRegistry.Snapshot(env.LegacyKeyPath), backedUp, absent);
    }

    /// <summary>Restaura ficheros, registro y accesos directos desde el diario. Devuelve false si algo no se pudo restaurar.</summary>
    private bool Rollback(string directory, InstallJournal journal)
    {
        var work = Path.Combine(directory, Product.WorkDirectory);
        var backup = Path.Combine(work, "backup");
        var ok = true;
        void Try(string what, Action action)
        {
            try { action(); }
            catch (Exception ex) { ok = false; log.Error($"Rollback: {what}: {ex.Message}"); }
        }

        foreach (var entry in journal.Entries.Reverse())
        {
            Try(entry.Path, () =>
            {
                var target = SafePath.Combine(directory, entry.Path);
                var saved = SafePath.Combine(backup, entry.Path);
                if (File.Exists(saved)) MoveFile(saved, target, overwrite: true);
                else if (!entry.Existed && File.Exists(target)) DeleteFile(target);
            });
        }
        Try("registro", () =>
        {
            WindowsRegistry.Restore(env.UninstallKeyPath, journal.UninstallKey);
            WindowsRegistry.Restore(env.LegacyKeyPath, journal.LegacyKey);
        });
        var shortcuts = AllShortcuts();
        foreach (var path in journal.ShortcutsBackedUp)
            Try(path, () => File.Copy(Path.Combine(work, "shortcuts", $"{Array.IndexOf(shortcuts, path)}.lnk"), path, overwrite: true));
        foreach (var path in journal.ShortcutsAbsent)
            Try(path, () => File.Delete(path));

        if (!ok) return false;
        File.Delete(JournalPath(work));
        TryDeleteDirectory(work);
        foreach (var entry in journal.Entries.Where(e => !e.Existed))
            RemoveEmptyParents(directory, SafePath.Combine(directory, entry.Path));
        if (journal.CreatedTargetDirectory) DeleteIfEmpty(directory);
        log.Info("Rollback completado: estado anterior restaurado.");
        return true;
    }

    private void Extract(string staging, IProgress<SetupProgress>? progress, CancellationToken ct)
    {
        var files = Package.Manifest.Files;
        var total = Package.Manifest.TotalSize;
        long done = 0;
        var count = 0;
        foreach (var directory in files.Select(f => Path.GetDirectoryName(SafePath.Combine(staging, f.Path))!).Distinct())
            Directory.CreateDirectory(directory);
        PackageReader.ForEachFile(files, file =>
        {
            Package.Extract(file, SafePath.Combine(staging, file.Path), bytes => Interlocked.Add(ref done, bytes), ct);
            var finished = Interlocked.Increment(ref count);
            progress?.Report(new SetupProgress(SetupStage.Extracting, Interlocked.Read(ref done), total, finished, files.Count));
        }, ct);
    }

    private string[] AllShortcuts() =>
    [
        env.StartMenuShortcut,
        env.DesktopShortcut,
        Path.Combine(env.ProgramsDirectory, Product.LegacyShortcutName),
        Path.Combine(env.DesktopDirectory, Product.LegacyShortcutName),
    ];

    private static string JournalPath(string work) => Path.Combine(work, "journal.json");

    private static void WriteJournal(string work, InstallJournal journal)
    {
        var temporary = JournalPath(work) + ".tmp";
        File.WriteAllBytes(temporary, JsonSerializer.SerializeToUtf8Bytes(journal, SetupJson.Default.InstallJournal));
        File.Move(temporary, JournalPath(work), overwrite: true);
    }

    private static void ResetWorkDirectory(string work)
    {
        TryDeleteDirectory(work);
        var info = Directory.CreateDirectory(work);
        info.Attributes |= FileAttributes.Hidden;
    }

    private static void MoveFile(string source, string destination, bool overwrite = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Move(source, destination, overwrite);
    }

    /// <summary>Borra quitando antes el atributo de solo lectura (paridad con Inno).</summary>
    private static void DeleteFile(string path)
    {
        var attributes = File.GetAttributes(path);
        if (attributes.HasFlag(FileAttributes.ReadOnly)) File.SetAttributes(path, attributes & ~FileAttributes.ReadOnly);
        File.Delete(path);
    }

    private void TryDeleteFile(string path)
    {
        try { File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.Warn($"No se pudo borrar {path}: {ex.Message}"); }
    }

    private static void TryDeleteDirectory(string path)
    {
        try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static void DeleteIfEmpty(string directory)
    {
        try
        {
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Borra las carpetas vacías entre el fichero y la raíz (sin incluirla).</summary>
    private static void RemoveEmptyParents(string root, string file)
    {
        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        for (var current = Path.GetDirectoryName(file);
             current is not null && current.Length > rootFull.Length && SafePath.IsSameOrInside(current, rootFull);
             current = Path.GetDirectoryName(current))
        {
            try
            {
                if (!Directory.Exists(current)) continue;
                if (Directory.EnumerateFileSystemEntries(current).Any()) return;
                Directory.Delete(current);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return; }
        }
    }

    private static void ProbeWritable(string directory)
    {
        var probeDirectory = directory;
        while (!Directory.Exists(probeDirectory))
            probeDirectory = Path.GetDirectoryName(probeDirectory)
                             ?? throw new SetupException(SetupExitCode.InvalidArguments, $"La unidad de {directory} no existe.");
        var probe = Path.Combine(probeDirectory, $".abav1-write-{Guid.NewGuid():N}.tmp");
        try
        {
            using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            throw new SetupException(SetupExitCode.AccessDenied,
                $"No hay permiso de escritura en {probeDirectory}. Elige una carpeta de tu perfil de usuario.", ex);
        }
    }

    private static SetupException Wrap(Exception ex, bool isUpdate, bool rolledBack)
    {
        var code = SetupException.Classify(ex);
        if (code == SetupExitCode.Error && isUpdate) code = SetupExitCode.UpdateFailed;
        return ex is SetupException setup && setup.Code == code && setup.RolledBack == rolledBack
            ? setup
            : new SetupException(code, ex.Message, ex, rolledBack);
    }

    private static long Megabytes(long bytes) => bytes / (1024 * 1024);
}

/// <summary>Solo tests: simula un cierre inesperado en mitad del commit (no ejecuta el rollback).</summary>
internal sealed class SimulatedCrash : Exception;
