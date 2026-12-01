// Los tests de Windows se omiten con Skip.IfNot(OperatingSystem.IsWindows()), que el analizador no reconoce como guarda.
#pragma warning disable CA1416
using Microsoft.Win32;
using AbAv1Gui.Setup.Engine;
using AbAv1Gui.Setup.Engine.Installation;
using AbAv1Gui.Setup.Engine.Packaging;
using AbAv1Gui.Setup.Engine.Windows;
using Xunit;
using SetupProduct = AbAv1Gui.Setup.Engine.Product;

namespace AbAv1Gui.Tests.Setup;

/// <summary>
/// Motor real contra el sistema de ficheros y el registro, aislado: claves bajo
/// HKCU\Software\AbAv1GuiSetupTests\{guid} y carpetas temporales. Nunca toca la
/// instalación real de AB-AV1 GUI ni el menú Inicio del usuario. Solo Windows.
/// </summary>
public sealed class SetupEngineTests : IDisposable
{
    private readonly TempDir _temp = new();
    private readonly string _keyRoot = @"Software\AbAv1GuiSetupTests\" + Guid.NewGuid().ToString("N");
    private readonly SetupEnvironment _env;
    private readonly SetupLog _log;

    public SetupEngineTests()
    {
        _env = new SetupEnvironment(_keyRoot + @"\Uninstall", _keyRoot + @"\Legacy", _keyRoot + @"\Run",
            Path.Combine(_temp.Path, "Programs"), Path.Combine(_temp.Path, "Desktop"));
        Directory.CreateDirectory(_env.ProgramsDirectory);
        Directory.CreateDirectory(_env.DesktopDirectory);
        _log = new SetupLog(Path.Combine(_temp.Path, "setup.log"));
    }

    public void Dispose()
    {
        _log.Dispose();
        if (OperatingSystem.IsWindows()) Registry.CurrentUser.DeleteSubKeyTree(_keyRoot, throwOnMissingSubKey: false);
        _temp.Dispose();
    }

    private string AppDir => Path.Combine(_temp.Path, "Apps", "AB-AV1 GUI");

    private SetupEngine Engine(string version, Action<int>? fault = null) =>
        new(PackageReader.TryOpen(Package(version)), _env, _log) { AfterCommitStep = fault };

    private string Package(string version)
    {
        var path = Path.Combine(_temp.Path, $"Setup-{version}.exe");
        return File.Exists(path) ? path : SetupTestKit.Build(_temp.Path, version);
    }

    private void Install(string version, bool desktop = false, Action<int>? fault = null)
    {
        var engine = Engine(version, fault);
        engine.Install(engine.Prepare(AppDir), desktop, null, CancellationToken.None);
    }

    private string Read(string relative) => File.ReadAllText(Path.Combine(AppDir, relative));

    private string? UninstallValue(string name)
    {
        if (!OperatingSystem.IsWindows()) return null;
        using var key = Registry.CurrentUser.OpenSubKey(_env.UninstallKeyPath);
        return key?.GetValue(name)?.ToString();
    }

    [SkippableFact]
    public void Instalacion_limpia_crea_ficheros_registro_y_accesos()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");

        Assert.Equal("ab-av1 gui exe 1.0.0", Read(SetupProduct.ExeName));
        Assert.Equal("{\"hola\":\"こんにちは\"}", Read("Assets/i18n/ja.json"));
        Assert.True(File.Exists(Path.Combine(AppDir, "uninstall", SetupProduct.UninstallerName)));
        Assert.Equal("1.0.0", InstallRecord.TryRead(AppDir)!.Version);
        Assert.False(Directory.Exists(Path.Combine(AppDir, SetupProduct.WorkDirectory)));
        Assert.Equal("1.0.0", UninstallValue("DisplayVersion"));
        Assert.Equal(SetupProduct.DisplayName, UninstallValue("DisplayName"));
        Assert.Contains("/UNINSTALL", UninstallValue("UninstallString"));
        Assert.Contains("/VERYSILENT", UninstallValue("QuietUninstallString"));
        Assert.True(File.Exists(_env.StartMenuShortcut));
        Assert.False(File.Exists(_env.DesktopShortcut));
    }

    [SkippableFact]
    public void Actualizacion_sustituye_solo_ficheros_de_la_app_y_conserva_los_del_usuario()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0", desktop: true);
        File.WriteAllText(Path.Combine(AppDir, "notas-del-usuario.txt"), "mío");

        var v2 = SetupTestKit.Payload("2.0.0");
        v2.Remove("Archivo con espacios ñ.txt");
        v2["nuevo/extra.dll"] = "nuevo";
        SetupTestKit.Build(_temp.Path, "2.0.0", v2);
        var engine = Engine("2.0.0");
        var preflight = engine.Prepare(null);
        Assert.Equal(AppDir, preflight.Directory);
        Assert.Equal("1.0.0", preflight.Existing!.Version);
        Assert.True(preflight.Existing.DesktopShortcut);
        engine.Install(preflight, preflight.Existing.DesktopShortcut, null, CancellationToken.None);

        Assert.Equal("ab-av1 gui exe 2.0.0", Read(SetupProduct.ExeName));
        Assert.Equal("nuevo", Read("nuevo/extra.dll"));
        Assert.False(File.Exists(Path.Combine(AppDir, "Archivo con espacios ñ.txt")));
        Assert.Equal("mío", Read("notas-del-usuario.txt"));
        Assert.Equal("2.0.0", UninstallValue("DisplayVersion"));
        Assert.True(File.Exists(_env.DesktopShortcut));
    }

    [SkippableFact]
    public void Reinstalar_la_misma_version_funciona()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        File.Delete(Path.Combine(AppDir, "AbAv1Gui.dll"));
        Install("1.0.0");
        Assert.StartsWith("assembly 1.0.0", Read("AbAv1Gui.dll"));
    }

    [SkippableFact]
    public void Fallo_en_mitad_de_la_actualizacion_restaura_la_version_anterior()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        var error = Assert.Throws<SetupException>(() =>
            Install("2.0.0", fault: step => { if (step == 3) throw new IOException("disco desconectado"); }));

        Assert.Equal(SetupExitCode.UpdateFailed, error.Code);
        Assert.True(error.RolledBack);
        Assert.Equal("ab-av1 gui exe 1.0.0", Read(SetupProduct.ExeName));
        Assert.StartsWith("assembly 1.0.0", Read("AbAv1Gui.dll"));
        Assert.Equal("1.0.0", InstallRecord.TryRead(AppDir)!.Version);
        Assert.Equal("1.0.0", UninstallValue("DisplayVersion"));
        Assert.False(Directory.Exists(Path.Combine(AppDir, SetupProduct.WorkDirectory)));
    }

    [SkippableFact]
    public void Fallo_en_instalacion_limpia_no_deja_nada()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Assert.Throws<SetupException>(() => Install("1.0.0", fault: step => { if (step == 2) throw new IOException("x"); }));
        Assert.False(Directory.Exists(AppDir));
        Assert.Null(UninstallValue("DisplayVersion"));
        Assert.False(File.Exists(_env.StartMenuShortcut));
    }

    [SkippableFact]
    public void Fichero_bloqueado_aborta_con_FilesInUse_y_rollback()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        using (new FileStream(Path.Combine(AppDir, "AbAv1Gui.dll"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var error = Assert.Throws<SetupException>(() => Install("2.0.0"));
            Assert.Equal(SetupExitCode.FilesInUse, error.Code);
            Assert.True(error.RolledBack);
        }
        Assert.Equal("ab-av1 gui exe 1.0.0", Read(SetupProduct.ExeName));
    }

    [SkippableFact]
    public void Cierre_inesperado_se_recupera_en_la_siguiente_ejecucion()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        Assert.Throws<SimulatedCrash>(() => Install("2.0.0", fault: step => { if (step == 4) throw new SimulatedCrash(); }));
        Assert.True(File.Exists(Path.Combine(AppDir, SetupProduct.WorkDirectory, "journal.json")));

        Engine("1.0.0").RecoverPending(AppDir);
        Assert.Equal("ab-av1 gui exe 1.0.0", Read(SetupProduct.ExeName));
        Assert.StartsWith("assembly 1.0.0", Read("AbAv1Gui.dll"));
        Assert.False(Directory.Exists(Path.Combine(AppDir, SetupProduct.WorkDirectory)));

        Install("2.0.0");
        Assert.Equal("ab-av1 gui exe 2.0.0", Read(SetupProduct.ExeName));
    }

    [SkippableFact]
    public void Falta_de_espacio_se_detecta_antes_de_escribir()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        var engine = new SetupEngine(PackageReader.TryOpen(Package("1.0.0")), _env, _log) { FreeSpace = _ => 1024 };
        Assert.Equal(SetupExitCode.InsufficientSpace, Assert.Throws<SetupException>(() => engine.Prepare(AppDir)).Code);
        Assert.False(Directory.Exists(AppDir));
    }

    [SkippableFact]
    public void Sin_permisos_de_escritura_devuelve_AccessDenied()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var writable = true;
        try { using (File.Create(Path.Combine(programFiles, $".abav1-{Guid.NewGuid():N}"), 1, FileOptions.DeleteOnClose)) { } }
        catch (UnauthorizedAccessException) { writable = false; }
        Skip.If(writable, "Proceso elevado (p. ej. runner de CI): Program Files es escribible.");

        var error = Assert.Throws<SetupException>(() => Engine("1.0.0").Prepare(Path.Combine(programFiles, "AbAv1GuiTest")));
        Assert.Equal(SetupExitCode.AccessDenied, error.Code);
    }

    [SkippableFact]
    public void Carpeta_ajena_no_vacia_o_enlazada_se_rechaza()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        var foreign = Path.Combine(_temp.Path, "Documentos");
        Directory.CreateDirectory(foreign);
        File.WriteAllText(Path.Combine(foreign, "tesis.docx"), "no tocar");
        Assert.Equal(SetupExitCode.InvalidArguments, Assert.Throws<SetupException>(() => Engine("1.0.0").Prepare(foreign)).Code);

        var link = Path.Combine(_temp.Path, "enlace");
        try { Directory.CreateSymbolicLink(link, Path.Combine(_temp.Path, "Programs")); }
        catch (IOException) { return; } // sin privilegio de enlaces simbólicos: el resto ya se probó
        catch (UnauthorizedAccessException) { return; }
        Assert.Equal(SetupExitCode.AccessDenied, Assert.Throws<SetupException>(() => Engine("1.0.0").Prepare(link)).Code);
    }

    [SkippableFact]
    public void Otra_carpeta_con_una_instalacion_existente_devuelve_AlreadyInstalled()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        var error = Assert.Throws<SetupException>(() => Engine("2.0.0").Prepare(Path.Combine(_temp.Path, "Otra")));
        Assert.Equal(SetupExitCode.AlreadyInstalled, error.Code);
    }

    [SkippableFact]
    public void Desinstalar_borra_lo_instalado_y_conserva_lo_del_usuario()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0", desktop: true);
        File.WriteAllText(Path.Combine(AppDir, "notas-del-usuario.txt"), "mío");
        using (var run = Registry.CurrentUser.CreateSubKey(_env.RunKeyPath))
            run.SetValue(SetupProduct.RunValueName, $"\"{Path.Combine(AppDir, SetupProduct.ExeName)}\" --minimized");

        var parking = Path.Combine(_temp.Path, "parked.exe");
        Engine("1.0.0").Uninstall(null, parking, null, CancellationToken.None);

        Assert.False(File.Exists(Path.Combine(AppDir, SetupProduct.ExeName)));
        Assert.False(Directory.Exists(Path.Combine(AppDir, "runtimes")));
        Assert.False(Directory.Exists(Path.Combine(AppDir, "uninstall")));
        Assert.True(File.Exists(parking));
        Assert.Equal("mío", Read("notas-del-usuario.txt"));
        Assert.Null(UninstallValue("DisplayName"));
        Assert.False(File.Exists(_env.StartMenuShortcut));
        Assert.False(File.Exists(_env.DesktopShortcut));
        using var key = Registry.CurrentUser.OpenSubKey(_env.RunKeyPath);
        Assert.Null(key?.GetValue(SetupProduct.RunValueName));
    }

    [SkippableFact]
    public void Desinstalar_sin_install_json_no_borra_ficheros()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        File.Delete(InstallRecord.PathIn(AppDir));
        var error = Assert.Throws<SetupException>(() => Engine("1.0.0").Uninstall(null, null, null, CancellationToken.None));
        Assert.Equal(SetupExitCode.UninstallFailed, error.Code);
        Assert.True(File.Exists(Path.Combine(AppDir, SetupProduct.ExeName)));
        Assert.Null(UninstallValue("DisplayName"));
    }

    [SkippableFact]
    public void Desinstalar_con_otra_carpeta_o_sin_instalacion_falla()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Assert.Equal(SetupExitCode.NotInstalled,
            Assert.Throws<SetupException>(() => Engine("1.0.0").Uninstall(null, null, null, CancellationToken.None)).Code);
        Install("1.0.0");
        Assert.Equal(SetupExitCode.NotInstalled,
            Assert.Throws<SetupException>(() => Engine("1.0.0").Uninstall(Path.Combine(_temp.Path, "Otra"), null, null, CancellationToken.None)).Code);
        Assert.Equal(SetupExitCode.InvalidArguments,
            Assert.Throws<SetupException>(() => Engine("1.0.0").Uninstall(@"C:\Windows\System32", null, null, CancellationToken.None)).Code);
        Assert.True(File.Exists(Path.Combine(AppDir, SetupProduct.ExeName)));
    }

    [SkippableFact]
    public void Desinstalar_con_un_fichero_bloqueado_conserva_la_entrada_para_reintentar()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        Install("1.0.0");
        using (new FileStream(Path.Combine(AppDir, "AbAv1Gui.dll"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            var error = Assert.Throws<SetupException>(() =>
                Engine("1.0.0").Uninstall(null, Path.Combine(_temp.Path, "p.exe"), null, CancellationToken.None));
            Assert.Equal(SetupExitCode.UninstallFailed, error.Code);
        }
        Assert.Equal("1.0.0", UninstallValue("DisplayVersion"));
    }

    [SkippableFact]
    public void Migra_una_instalacion_de_Inno_Setup_sin_duplicar_entradas()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        SimulateInno();

        var engine = Engine("5.9.0");
        var preflight = engine.Prepare(null);
        Assert.True(preflight.Existing!.IsLegacyInno);
        Assert.True(preflight.Existing.DesktopShortcut);
        Assert.Equal(AppDir, preflight.Directory);
        engine.Install(preflight, preflight.Existing.DesktopShortcut, null, CancellationToken.None);

        Assert.Equal("ab-av1 gui exe 5.9.0", Read(SetupProduct.ExeName));
        Assert.False(File.Exists(Path.Combine(AppDir, "unins000.exe")));
        Assert.False(File.Exists(Path.Combine(AppDir, "unins000.dat")));
        Assert.Equal("mío", Read("notas-del-usuario.txt"));
        Assert.Equal("legacy", Read("vieja.dll")); // sin inventario de Inno: lo desconocido no se borra
        using (var legacy = Registry.CurrentUser.OpenSubKey(_env.LegacyKeyPath)) Assert.Null(legacy);
        Assert.Equal("5.9.0", UninstallValue("DisplayVersion"));
        Assert.True(File.Exists(_env.DesktopShortcut));
        Assert.False(File.Exists(Path.Combine(_env.ProgramsDirectory, SetupProduct.LegacyShortcutName)));
    }

    [SkippableFact]
    public void Migracion_fallida_deja_Inno_Setup_intacto()
    {
        Skip.IfNot(OperatingSystem.IsWindows());
        SimulateInno();
        Assert.Throws<SetupException>(() => Install("5.9.0", fault: step => { if (step == 1) throw new IOException("x"); }));

        Assert.Equal("old exe", Read(SetupProduct.ExeName));
        Assert.Equal("inno", Read("unins000.exe"));
        using (var legacy = Registry.CurrentUser.OpenSubKey(_env.LegacyKeyPath)) Assert.NotNull(legacy);
        Assert.Null(UninstallValue("DisplayName"));
        Assert.True(File.Exists(Path.Combine(_env.ProgramsDirectory, SetupProduct.LegacyShortcutName)));
    }

    private void SimulateInno()
    {
        Directory.CreateDirectory(AppDir);
        File.WriteAllText(Path.Combine(AppDir, SetupProduct.ExeName), "old exe");
        File.WriteAllText(Path.Combine(AppDir, "vieja.dll"), "legacy");
        File.WriteAllText(Path.Combine(AppDir, "unins000.exe"), "inno");
        File.WriteAllText(Path.Combine(AppDir, "unins000.dat"), "inno");
        File.WriteAllText(Path.Combine(AppDir, "notas-del-usuario.txt"), "mío");
        File.WriteAllText(_env.StartMenuShortcut, "lnk");
        File.WriteAllText(Path.Combine(_env.ProgramsDirectory, SetupProduct.LegacyShortcutName), "lnk");
        if (!OperatingSystem.IsWindows()) return;
        using var key = Registry.CurrentUser.CreateSubKey(_env.LegacyKeyPath);
        key.SetValue("Inno Setup: App Path", AppDir);
        key.SetValue("InstallLocation", AppDir + "\\");
        key.SetValue("DisplayVersion", "0.9.0");
        key.SetValue("Inno Setup: Selected Tasks", "desktopicon");
        key.SetValue("EstimatedSize", 123456, RegistryValueKind.DWord);
    }
}
