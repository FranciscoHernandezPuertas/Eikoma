using System.Globalization;
using AbAv1Gui.Core.Persistence;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Runner;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.ViewModels;
using AbAv1Gui.Desktop.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace AbAv1Gui.Desktop;

public partial class App : Application
{
    private readonly AtomicJsonStore<AppSettings> _settingsStore = new(AppPaths.SettingsFile);
    private readonly AtomicJsonStore<EncodeQueue> _queueStore = new(AppPaths.QueueFile);
    private readonly ThemeService _theme = new();
    private AppSettings _settings = new();
    private EncodeQueue _queue = new();

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public static string LogPath(QueueItem item) =>
        Path.Combine(AppPaths.LogsDir, $"{Path.GetFileNameWithoutExtension(item.SourcePath)}-{item.Id.ToString()[..8]}.log");

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
        {
            base.OnFrameworkInitializationCompleted();
            return;
        }

        _settings = _settingsStore.Load(() => new AppSettings());
        Localizer.Instance.SetLanguage(_settings.Language);
        ApplyLook();

        if (Program.InstanceLock is null)
        {
            // Otra instancia ya gestiona la cola: abrir una segunda pisaría queue.json y sus temporales.
            desktop.MainWindow = new SukiUI.Controls.SukiWindow
            {
                Title = "AB-AV1 GUI", Width = 420, SizeToContent = Avalonia.Controls.SizeToContent.Height,
                Content = new Avalonia.Controls.TextBlock
                {
                    Text = Localizer.Instance["dialog.alreadyRunning"], Margin = new Thickness(24),
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                },
            };
            base.OnFrameworkInitializationCompleted();
            return;
        }

        _queue = _queueStore.Load(() => new EncodeQueue());
        _theme.WatchSystemTheme(() => { if (_settings.Theme == VineThemes.SystemKey) ApplyLook(); });

        // Lo que quedó a medias de la sesión anterior vuelve a Pendiente; sus temporales se borran.
        var files = new SystemFileOps();
        // Si alguno sigue en uso se deja: el escáner ignora los .partial y el arranque no se bloquea.
        TempCleaner.TryDeleteAll(files, _queue.NormalizeOnStartup());
        SaveQueue();

        var queueVm = new QueueViewModel(_queue, () => _settings, new ProcessToolRunner(() => _settings), files, SaveQueue,
            PowerActions.Execute, t => Task.Delay(t), a => Dispatcher.UIThread.Post(a));
        var shell = new ShellViewModel(queueVm, new SettingsViewModel(_settings, SaveSettings, ApplyLook));
        queueVm.SettingsChanged += SaveSettings;
        queueVm.Notice += text => shell.Notice = text;
        queueVm.Runner.Log += AppendLog;

        var window = new MainWindow { DataContext = shell };
        queueVm.CloseRequested += () => desktop.Shutdown();
        desktop.MainWindow = window;
        window.Opened += async (_, _) => await OnOpenedAsync(window, queueVm);
        base.OnFrameworkInitializationCompleted();
    }

    private async Task OnOpenedAsync(MainWindow window, QueueViewModel queueVm)
    {
        var l = Localizer.Instance;
        var missing = Enum.GetValues<Tool>().Where(t => BinaryLocator.Find(t, _settings.ToolsDir) is null)
            .Select(BinaryLocator.FileName).ToList();
        if (missing.Count > 0)
            await Dialogs.ChoiceAsync(window, l["dialog.missingTitle"],
                string.Format(CultureInfo.InvariantCulture, l["dialog.missingMessage"], string.Join(", ", missing)), l["dialog.ok"]);

        var pending = _queue.Items.Count(i => i.State == ItemState.Pending);
        if (pending == 0) return;
        if (Program.Args.Contains("--resume"))
        {
            await queueVm.StartAsync();
            return;
        }
        var choice = await Dialogs.ChoiceAsync(window, l["dialog.resumeTitle"],
            string.Format(CultureInfo.InvariantCulture, l["dialog.resumeMessage"], pending), l["dialog.resume"], l["dialog.discard"]);
        if (choice == 0) await queueVm.StartAsync();
        else if (choice == 1) queueVm.DiscardPending();
    }

    private void ApplyLook() => _theme.Apply(_settings.Theme, _settings.ThemeMode);
    private void SaveSettings() => _settingsStore.Save(_settings);
    private void SaveQueue() => _queueStore.Save(_queue);

    private static void AppendLog(QueueItem item, string line)
    {
        try
        {
            File.AppendAllText(LogPath(item), $"{DateTime.Now:HH:mm:ss} {Localizer.Instance.Translate(line)}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // El log es informativo: nunca detiene la cola.
        }
    }
}
