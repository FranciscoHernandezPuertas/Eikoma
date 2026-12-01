namespace AbAv1Gui.Setup.Engine.Windows;

/// <summary>
/// Ubicaciones de integración con Windows. Todo es por usuario (HKCU y carpetas
/// del perfil): el instalador nunca necesita UAC. Los tests sustituyen las rutas
/// por una subclave y carpetas temporales para no tocar la instalación real.
/// </summary>
public sealed record SetupEnvironment(
    string UninstallKeyPath,
    string LegacyKeyPath,
    string RunKeyPath,
    string ProgramsDirectory,
    string DesktopDirectory)
{
    public const string UninstallRoot = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\";

    public static SetupEnvironment Default => new(
        UninstallRoot + Product.AppId,
        UninstallRoot + Product.AppId + "_is1",
        @"Software\Microsoft\Windows\CurrentVersion\Run",
        Environment.GetFolderPath(Environment.SpecialFolder.Programs),
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));

    public string StartMenuShortcut => Path.Combine(ProgramsDirectory, Product.ShortcutName);
    public string DesktopShortcut => Path.Combine(DesktopDirectory, Product.ShortcutName);
}
