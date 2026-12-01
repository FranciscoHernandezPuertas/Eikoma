using System.Globalization;
using System.Runtime.Versioning;
using Microsoft.Win32;
using AbAv1Gui.Setup.Engine.Installation;

namespace AbAv1Gui.Setup.Engine.Windows;

/// <summary>Instalación detectada (propia o hecha por el instalador Inno Setup anterior).</summary>
public sealed record ExistingInstall(string Directory, string Version, bool IsLegacyInno, bool DesktopShortcut);

/// <summary>Entrada de "Aplicaciones instaladas" en HKCU y su instantánea para rollback.</summary>
[SupportedOSPlatform("windows")]
public static class WindowsRegistry
{
    public static ExistingInstall? Detect(SetupEnvironment env)
    {
        using (var key = Registry.CurrentUser.OpenSubKey(env.UninstallKeyPath))
        {
            if (key?.GetValue("InstallLocation") is string location && location.Length > 0)
            {
                var directory = Path.TrimEndingDirectorySeparator(location);
                var desktop = InstallRecord.TryRead(directory)?.DesktopShortcut ?? File.Exists(env.DesktopShortcut);
                return new ExistingInstall(directory, key.GetValue("DisplayVersion") as string ?? "0.0.0", false, desktop);
            }
        }
        using (var legacy = Registry.CurrentUser.OpenSubKey(env.LegacyKeyPath))
        {
            var location = legacy?.GetValue("Inno Setup: App Path") as string ?? legacy?.GetValue("InstallLocation") as string;
            if (string.IsNullOrEmpty(location)) return null;
            var tasks = legacy!.GetValue("Inno Setup: Selected Tasks") as string ?? "";
            var desktop = tasks.Split(',').Any(t => t.Trim().Equals("desktopicon", StringComparison.OrdinalIgnoreCase));
            return new ExistingInstall(Path.TrimEndingDirectorySeparator(location),
                legacy.GetValue("DisplayVersion") as string ?? "0.0.0", true, desktop);
        }
    }

    public static void WriteUninstallEntry(SetupEnvironment env, string directory, string version, long sizeBytes)
    {
        var uninstaller = Path.Combine(directory, Product.UninstallDirectory, Product.UninstallerName);
        using var key = Registry.CurrentUser.CreateSubKey(env.UninstallKeyPath, writable: true);
        key.SetValue("DisplayName", Product.DisplayName);
        key.SetValue("DisplayVersion", version);
        key.SetValue("Publisher", Product.Publisher);
        key.SetValue("DisplayIcon", $"\"{Path.Combine(directory, Product.ExeName)}\",0");
        key.SetValue("InstallLocation", directory + Path.DirectorySeparatorChar);
        key.SetValue("UninstallString", $"\"{uninstaller}\" /UNINSTALL");
        key.SetValue("QuietUninstallString", $"\"{uninstaller}\" /UNINSTALL /VERYSILENT /SUPPRESSMSGBOXES /NORESTART");
        key.SetValue("URLInfoAbout", Product.Url);
        key.SetValue("HelpLink", Product.Url);
        key.SetValue("URLUpdateInfo", Product.ReleasesUrl);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
        key.SetValue("EstimatedSize", (int)Math.Min(int.MaxValue, sizeBytes / 1024), RegistryValueKind.DWord);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    public static void DeleteKey(string path) => Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);

    /// <summary>Valores de una clave (null si no existe). Solo tipos de texto y numéricos: son los que usan estas claves.</summary>
    public static IReadOnlyList<RegistryValueSnapshot>? Snapshot(string path)
    {
        using var key = Registry.CurrentUser.OpenSubKey(path);
        if (key is null) return null;
        var values = new List<RegistryValueSnapshot>();
        foreach (var name in key.GetValueNames())
        {
            var kind = key.GetValueKind(name);
            var data = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (kind is RegistryValueKind.String or RegistryValueKind.ExpandString or RegistryValueKind.DWord or RegistryValueKind.QWord)
                values.Add(new RegistryValueSnapshot(name, kind.ToString(), Convert.ToString(data, CultureInfo.InvariantCulture) ?? ""));
        }
        return values;
    }

    public static void Restore(string path, IReadOnlyList<RegistryValueSnapshot>? snapshot)
    {
        DeleteKey(path);
        if (snapshot is null) return;
        using var key = Registry.CurrentUser.CreateSubKey(path, writable: true);
        foreach (var value in snapshot)
        {
            var kind = Enum.Parse<RegistryValueKind>(value.Kind);
            object data = kind switch
            {
                // GetValue devuelve los DWORD como int (con signo): se guardan y se leen igual.
                RegistryValueKind.DWord => int.Parse(value.Data, CultureInfo.InvariantCulture),
                RegistryValueKind.QWord => long.Parse(value.Data, CultureInfo.InvariantCulture),
                _ => value.Data,
            };
            key.SetValue(value.Name, data, kind);
        }
    }

    /// <summary>Quita el arranque automático de la app solo si apunta a esta instalación.</summary>
    public static void RemoveRunValueIfInside(SetupEnvironment env, string directory, SetupLog log)
    {
        using var key = Registry.CurrentUser.OpenSubKey(env.RunKeyPath, writable: true);
        if (key?.GetValue(Product.RunValueName) is not string command) return;
        var exe = command.Trim().StartsWith('"') ? command.Trim().Split('"')[1] : command.Trim().Split(' ')[0];
        if (exe.Length == 0 || !Path.IsPathFullyQualified(exe) || !Packaging.SafePath.IsSameOrInside(exe, directory)) return;
        key.DeleteValue(Product.RunValueName, throwOnMissingValue: false);
        log.Info("Arranque automático retirado (apuntaba a la instalación eliminada).");
    }
}
