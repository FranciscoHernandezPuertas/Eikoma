using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace AbAv1Gui.Setup;

public sealed partial class App : Application
{
    /// <summary>Lo crea Program antes de arrancar Avalonia (el motor ya está listo).</summary>
    internal static SetupViewModel? ViewModel { get; set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && ViewModel is { } vm)
        {
            desktop.MainWindow = new MainWindow(vm);
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.Exit += (_, e) => e.ApplicationExitCode = vm.ExitCode;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
