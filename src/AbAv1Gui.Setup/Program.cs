using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Avalonia;
using AbAv1Gui.Setup.Engine;
using AbAv1Gui.Setup.Engine.Installation;
using AbAv1Gui.Setup.Engine.Packaging;
using AbAv1Gui.Setup.Engine.Windows;

// El instalador solo existe para Windows (el motor usa registro, COM y procesos).
[assembly: SupportedOSPlatform("windows")]

namespace AbAv1Gui.Setup;

/// <summary>
/// Punto de entrada. /VERYSILENT y /VERIFY nunca inicializan Avalonia; el resto
/// abre el asistente. Sin paquete incrustado el ejecutable es el desinstalador.
/// </summary>
internal static partial class Program
{
    private const string UninstallTempPrefix = "AbAv1Gui-Uninstall-";

    [STAThread]
    public static int Main(string[] args)
    {
        // Solo DLL del sistema desde System32: el Setup.exe suele ejecutarse desde
        // Descargas, donde una DLL plantada no debe cargarse (DLL planting).
        SetDefaultDllDirectories(LoadLibrarySearchSystem32);

        SetupCommandLine line;
        try
        {
            line = SetupCommandLine.Parse(args);
        }
        catch (SetupException ex)
        {
            if (!args.Any(a => a.Contains("SUPPRESSMSGBOXES", StringComparison.OrdinalIgnoreCase)))
                ShowMessage(ex.Message + "\n\n" + SetupCommandLine.Usage, error: true);
            return (int)ex.Code;
        }
        if (line.Mode == SetupMode.Help)
        {
            ShowMessage(SetupCommandLine.Usage, error: false);
            return 0;
        }

        using var log = new SetupLog(line.LogPath ?? SetupLog.DefaultPath());
        log.Info($"AB-AV1 GUI Setup {typeof(Program).Assembly.GetName().Version} · {RuntimeInformation.OSDescription} · " +
                 $"{RuntimeInformation.ProcessArchitecture} · args: {string.Join(' ', args)}");
        try
        {
            if (Environment.OSVersion.Version < Product.MinimumWindows)
                throw new SetupException(SetupExitCode.UnsupportedSystem,
                    $"AB-AV1 GUI necesita Windows 10 versión 1809 o posterior ({Environment.OSVersion.Version}).");
            CleanStaleUninstallCopies(log);

            var self = Environment.ProcessPath ?? throw new SetupException(SetupExitCode.Error, "No se conoce la ruta del ejecutable.");
            var package = PackageReader.TryOpen(self);
            var mode = line.Mode == SetupMode.Install && package is null ? SetupMode.Uninstall : line.Mode;
            if (package is null && mode == SetupMode.Verify)
                throw new SetupException(SetupExitCode.CorruptPackage, "Este ejecutable no contiene ningún paquete de instalación.");
            if (package is not null) log.Info($"Paquete: AB-AV1 GUI {package.Manifest.Version} ({package.Manifest.Rid}), {package.Manifest.Files.Count} ficheros.");

            string? parking = null;
            if (mode == SetupMode.Uninstall)
            {
                if (RunningFromInstallation(self) is { } installDirectory)
                    return RelaunchFromTemp(self, args, installDirectory, log);
                if (IsTempUninstallCopy(self)) parking = Path.Combine(Path.GetDirectoryName(self)!, "parked-" + Product.UninstallerName);
            }

            var engine = new SetupEngine(package, SetupEnvironment.Default, log);
            if (mode == SetupMode.Verify)
            {
                engine.Verify(null, CancellationToken.None);
                return 0;
            }
            if (line.VerySilent) return RunHeadless(engine, line, mode, parking, log);

            App.ViewModel = new SetupViewModel(engine, package, line, mode, parking, log);
            return AppBuilder.Configure<App>().UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            log.Error(ex.ToString());
            if (!line.SuppressMessageBoxes) ShowMessage(ex.Message + (log.Path is null ? "" : $"\n\nLog: {log.Path}"), error: true);
            return (int)SetupException.Classify(ex);
        }
    }

    /// <summary>/VERYSILENT: sin ventanas. Los errores se notifican como Inno (cuadro de mensaje salvo /SUPPRESSMSGBOXES).</summary>
    private static int RunHeadless(SetupEngine engine, SetupCommandLine line, SetupMode mode, string? parking, SetupLog log)
    {
        if (mode == SetupMode.Uninstall)
        {
            engine.Uninstall(line.Directory, parking, null, CancellationToken.None);
            return 0;
        }
        var preflight = engine.Prepare(line.Directory);
        if (line.UpdateOnly && preflight.Existing is null)
            throw new SetupException(SetupExitCode.NotInstalled, "/UPDATE: no hay ninguna instalación que actualizar.");
        engine.Install(preflight, line.DesktopShortcut ?? preflight.Existing?.DesktopShortcut ?? false, null, CancellationToken.None);
        if (line.Relaunch) AppLauncher.Launch(preflight.Directory, line.RelaunchResume ? "--resume" : null, log);
        return 0;
    }

    /// <summary>
    /// Si este ejecutable es el desinstalador de una instalación (<c>…\uninstall\AbAv1Gui-Uninstall.exe</c>),
    /// devuelve la carpeta instalada: no puede borrarse a sí mismo y se relanza desde %TEMP%.
    /// </summary>
    private static string? RunningFromInstallation(string self)
    {
        var folder = Path.GetDirectoryName(self);
        if (folder is null || !Path.GetFileName(folder).Equals(Product.UninstallDirectory, StringComparison.OrdinalIgnoreCase)) return null;
        var installDirectory = Path.GetDirectoryName(folder);
        return installDirectory is not null && File.Exists(InstallRecord.PathIn(installDirectory)) ? installDirectory : null;
    }

    private static bool IsTempUninstallCopy(string self) =>
        Path.GetFileName(Path.GetDirectoryName(self) ?? "").StartsWith(UninstallTempPrefix, StringComparison.Ordinal) &&
        SafePath.IsSameOrInside(self, Path.GetTempPath());

    /// <summary>
    /// Fase 1 de la desinstalación: copia a una carpeta nueva de %TEMP% y espera a
    /// la copia para devolver su código de salida (los scripts de QuietUninstallString
    /// esperan el resultado real). La copia mueve este ejecutable fuera al terminar.
    /// </summary>
    private static int RelaunchFromTemp(string self, string[] args, string installDirectory, SetupLog log)
    {
        var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), UninstallTempPrefix + Guid.NewGuid().ToString("N")));
        var copy = Path.Combine(temp.FullName, Product.UninstallerName);
        File.Copy(self, copy);
        var start = new ProcessStartInfo(copy) { UseShellExecute = false, WorkingDirectory = temp.FullName };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        if (!args.Any(a => a.TrimStart('/', '-').Equals("UNINSTALL", StringComparison.OrdinalIgnoreCase))) start.ArgumentList.Add("/UNINSTALL");
        if (!args.Any(a => a.TrimStart('/', '-').StartsWith("DIR=", StringComparison.OrdinalIgnoreCase))) start.ArgumentList.Add("/DIR=" + installDirectory);
        log.Info($"Relanzando el desinstalador desde {copy}.");
        // Sin `using`: al terminar, la copia ya ha apartado este .exe (single-file), y Process.Dispose
        // carga ensamblados perezosamente desde él (FileNotFoundException → código 1 aunque la
        // desinstalación fuese bien). Tras WaitForExit solo se lee el código; el SO cierra el handle.
        var child = Process.Start(start) ?? throw new SetupException(SetupExitCode.UninstallFailed, "No se pudo iniciar el desinstalador temporal.");
        child.WaitForExit();
        return child.ExitCode;
    }

    /// <summary>Restos de desinstalaciones anteriores en %TEMP% (no se pueden borrar a sí mismos).</summary>
    private static void CleanStaleUninstallCopies(SetupLog log)
    {
        try
        {
            foreach (var directory in Directory.EnumerateDirectories(Path.GetTempPath(), UninstallTempPrefix + "*"))
            {
                if (Environment.ProcessPath is { } self && SafePath.IsSameOrInside(self, directory)) continue;
                try { Directory.Delete(directory, recursive: true); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { log.Info($"Resto temporal en uso: {directory}"); }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warn($"No se pudo revisar %TEMP%: {ex.Message}");
        }
    }

    private static void ShowMessage(string text, bool error) =>
        MessageBoxW(0, text, Product.DisplayName, error ? MbIconError : MbIconInformation);

    private const uint LoadLibrarySearchSystem32 = 0x00000800;
    private const uint MbIconError = 0x10;
    private const uint MbIconInformation = 0x40;

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetDefaultDllDirectories(uint flags);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int MessageBoxW(nint owner, string text, string caption, uint type);
}
