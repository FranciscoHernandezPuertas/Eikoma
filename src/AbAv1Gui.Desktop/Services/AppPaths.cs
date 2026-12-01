namespace AbAv1Gui.Desktop.Services;

public static class AppPaths
{
    public static string DataDir { get; } = Create(MigrateLegacy(ResolveDataDir()));
    public static string QueueFile => Path.Combine(DataDir, "queue.json");
    public static string SettingsFile => Path.Combine(DataDir, "settings.json");
    public static string LogsDir { get; } = Create(Path.Combine(DataDir, "logs"));

    private static string ResolveDataDir(string? name = null)
    {
        if (OperatingSystem.IsWindows())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), name ?? "Eikoma");
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
            return Path.Combine(home, "Library", "Application Support", name ?? "Eikoma");
        var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        return Path.Combine(string.IsNullOrWhiteSpace(xdg) ? Path.Combine(home, ".config") : xdg, name?.ToLowerInvariant() ?? "eikoma");
    }

    /// <summary>
    /// La app se llamó AB-AV1 GUI: su carpeta de datos (ajustes, cola y logs) se renombra a la nueva la primera
    /// vez. Si no se puede (en uso, permisos), se sigue con la nueva vacía y la vieja queda intacta.
    /// </summary>
    public static string MigrateLegacy(string dir, string? legacy = null)
    {
        legacy ??= ResolveDataDir("AB-AV1-GUI");
        try
        {
            if (!Directory.Exists(dir) && Directory.Exists(legacy)) Directory.Move(legacy, dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
        return dir;
    }

    private static string Create(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }
}
