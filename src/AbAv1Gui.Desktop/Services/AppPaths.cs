namespace AbAv1Gui.Desktop.Services;

public static class AppPaths
{
    public static string DataDir { get; } = Create(ResolveDataDir());
    public static string QueueFile => Path.Combine(DataDir, "queue.json");
    public static string SettingsFile => Path.Combine(DataDir, "settings.json");
    public static string LogsDir { get; } = Create(Path.Combine(DataDir, "logs"));

    private static string ResolveDataDir()
    {
        if (OperatingSystem.IsWindows())
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AB-AV1-GUI");
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
            return Path.Combine(home, "Library", "Application Support", "AB-AV1-GUI");
        var xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        return Path.Combine(string.IsNullOrWhiteSpace(xdg) ? Path.Combine(home, ".config") : xdg, "ab-av1-gui");
    }

    private static string Create(string dir)
    {
        Directory.CreateDirectory(dir);
        return dir;
    }
}
