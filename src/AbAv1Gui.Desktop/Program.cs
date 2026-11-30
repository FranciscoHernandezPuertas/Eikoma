using Avalonia;

namespace AbAv1Gui.Desktop;

internal static class Program
{
    public static string[] Args { get; private set; } = [];

    /// <summary>null si ya hay otra instancia abierta (la app solo muestra un aviso y se cierra).</summary>
    public static IDisposable? InstanceLock { get; private set; }

    [STAThread]
    public static void Main(string[] args)
    {
        Args = args;
        InstanceLock = Services.SingleInstance.TryAcquire(Services.AppPaths.DataDir);
        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        finally
        {
            InstanceLock?.Dispose();
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
