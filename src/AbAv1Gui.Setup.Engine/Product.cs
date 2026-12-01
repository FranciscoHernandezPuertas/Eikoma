namespace AbAv1Gui.Setup.Engine;

/// <summary>
/// Identidad de AB-AV1 GUI en Windows (port de VineOrb.Setup.Engine/Product.cs). AppId propio: la
/// migración desde Inno Setup del motor se conserva tal cual, pero nunca encuentra nada.
/// </summary>
public static class Product
{
    public const string AppId = "{D72C45CB-E6E3-4FCB-96EE-F7F037640ADF}";
    public const string DisplayName = "AB-AV1 GUI";
    public const string Publisher = "AB-AV1 GUI";
    public const string Url = "https://github.com/FranciscoHernandezPuertas/AB-AV1-GUI";
    public const string ReleasesUrl = "https://github.com/FranciscoHernandezPuertas/AB-AV1-GUI/releases";
    public const string ExeName = "AbAv1Gui.exe";
    public const string ProcessName = "AbAv1Gui";
    public const string ShortcutName = "AB-AV1 GUI.lnk";

    /// <summary>Accesos de la marca anterior (paridad con [InstallDelete] del .iss).</summary>
    // AB-AV1 GUI nunca tuvo accesos de otra marca: el motor (y sus tests) borran este nombre, que no existe.
    public const string LegacyShortcutName = "AB-AV1 GUI (legacy).lnk";

    /// <summary>Valor de arranque automático que crea la app (WindowsAutostart).</summary>
    public const string RunValueName = "AB-AV1 GUI";

    /// <summary>Subcarpeta reservada del instalador dentro de la carpeta de la app.</summary>
    public const string UninstallDirectory = "uninstall";
    public const string UninstallerName = "AbAv1Gui-Uninstall.exe";
    public const string RecordName = "install.json";

    /// <summary>Carpeta de trabajo (staging, backup y diario) dentro de la carpeta de la app.</summary>
    public const string WorkDirectory = ".abav1-setup";

    /// <summary>Windows 10 1809, mismo mínimo que MinVersion del .iss.</summary>
    public static readonly Version MinimumWindows = new(10, 0, 17763);

    public static string DefaultInstallDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", DisplayName);

    /// <summary>Datos del usuario (AppPaths.Root de la app): el instalador nunca los toca.</summary>
    public static string UserDataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AB-AV1-GUI");
}
