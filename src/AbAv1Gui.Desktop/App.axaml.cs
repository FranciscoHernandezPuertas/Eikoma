using System.Globalization;
using AbAv1Gui.Core.Automation;
using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.History;
using AbAv1Gui.Core.Persistence;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Runner;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Core.Updates;
using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.ViewModels;
using AbAv1Gui.Desktop.Views;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;

namespace AbAv1Gui.Desktop;

public partial class App : Application
{
    private readonly AtomicJsonStore<AppSettings> _settingsStore = new(AppPaths.SettingsFile);
    private readonly AtomicJsonStore<EncodeQueue> _queueStore = new(AppPaths.QueueFile);
    private readonly AtomicJsonStore<List<HistoryEntry>> _historyStore = new(Path.Combine(AppPaths.DataDir, "history.json"));
    private readonly ThemeService _theme = new();
    private MainWindow? _window;
    private string? _appliedMode;
    private AppSettings _settings = new();
    private EncodeQueue _queue = new();
    private GpuCapabilities? _gpu;
    private Task _gpuDetection = Task.CompletedTask;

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
        _settings.Normalize();
        // Tema de otra versión o editado a mano: "Sistema", para que la galería marque alguno.
        if (!VineThemes.IsKnown(_settings.Theme)) _settings.Theme = VineThemes.SystemKey;
        Localizer.Instance.SetLanguage(_settings.Language);
        ApplyLook();

        if (Program.InstanceLock is null)
        {
            // Otra instancia ya gestiona la cola: abrir una segunda pisaría queue.json y sus temporales.
            desktop.MainWindow = new SukiUI.Controls.SukiWindow
            {
                Title = "Eikoma", Width = 420, SizeToContent = Avalonia.Controls.SizeToContent.Height,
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

        var tools = new ProcessToolRunner(() => _settings);
        var settingsVm = new SettingsViewModel(_settings, SaveSettings, ApplyLook, () => _gpu, () => DetectGpu(tools));
        _gpuDetection = DetectGpu(tools);
        _gpuDetection.ContinueWith(_ => Dispatcher.UIThread.Post(settingsVm.RefreshGpu), TaskScheduler.Default);
        var queueVm = new QueueViewModel(_queue, () => _settings, tools, files, SaveQueue,
            PowerActions.Execute, t => Task.Delay(t), a => Dispatcher.UIThread.Post(a),
            () => _gpu ?? GpuCapabilities.None, () => _gpuDetection);
        var history = _historyStore.Load(() => new List<HistoryEntry>());
        var historyVm = new HistoryViewModel(history, () => _historyStore.Save(history));
        var shell = new ShellViewModel(queueVm, settingsVm, historyVm);
        queueVm.SettingsChanged += SaveSettings;
        queueVm.Notice += text => shell.Notice = text;
        queueVm.Runner.Log += AppendLog;

        var window = _window = new MainWindow { DataContext = shell };
        var watcher = new FolderWatcher(_settings, new AtomicJsonStore<HashSet<string>>(Path.Combine(AppPaths.DataDir, "watched-seen.json")));
        var automation = new AutomationService(_settings, queueVm, IdleTime.Get, () => DateTime.Now);
        settingsVm.WatchedFolderAdded = folder => Task.Run(() => watcher.Baseline(folder));
        queueVm.Runner.ItemChanged += item =>
        {
            var state = item.State; // el hilo del runner sigue: se fija el estado del momento
            if (state == ItemState.Done) watcher.MarkSeen([item.SourcePath, item.OutputPath]); // una salida con plantilla propia no es "nueva"
            Dispatcher.UIThread.Post(() =>
            {
                if (state == ItemState.Done) historyVm.Add(item);
                else if (state == ItemState.Failed) Notify("notify.failedTitle",
                    $"{Path.GetFileName(item.SourcePath)}: {Localizer.Instance.Translate(item.Reason)}", "warning");
            });
        };
        queueVm.Completed += () => Notify("notify.doneTitle", Localizer.Instance.Translate($"notify.doneMessage|{queueVm.SavedText}"), "white_check_mark");
        var polling = false;
        async Task PollWatchedAsync()
        {
            if (polling || _settings.WatchedFolders.Count == 0) return;
            polling = true;
            try
            {
                var found = await Task.Run(() => watcher.Poll(DateTime.UtcNow));
                if (found.Count > 0 && queueVm.AddFiles(found) is var added and > 0)
                {
                    shell.Notice = Localizer.Instance.Translate($"watch.added|{added}");
                    automation.RequestStart();
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Antivirus, disco de red o un vídeo que desaparece: no tumba la app con la cola en marcha; otro sondeo lo reintenta.
            }
            finally { polling = false; }
        }
        var tray = CreateTray(window);
        queueVm.CloseRequested += () => desktop.Shutdown();
        desktop.MainWindow = window;
        var updates = CreateUpdates(window, queueVm, shell, () => desktop.Shutdown());
        settingsVm.AttachUpdates(updates);
        window.Opened += async (_, _) => await OnOpenedAsync(window, queueVm);
        window.Opened += async (_, _) => await updates.CheckAsync(manual: false);
        window.Opened += async (_, _) => await PollWatchedAsync();
        new DispatcherTimer(TimeSpan.FromSeconds(5), DispatcherPriority.Background, (_, _) =>
        {
            automation.Tick();
            if (_settings.ThemeMode == "time" && EffectiveMode(DateTime.Now) != _appliedMode) ApplyLook();
            tray.ToolTipText = queueVm.IsRunning && queueVm.CurrentName is { } name ? $"Eikoma · {name} · {queueVm.Percent} %" : "Eikoma";
        }).Start();
        new DispatcherTimer(TimeSpan.FromMinutes(5), DispatcherPriority.Background, async (_, _) => await PollWatchedAsync()).Start();
        // Una vez al día: se mira cada hora si ya toca (el PC puede pasar días encendido convirtiendo).
        new DispatcherTimer(TimeSpan.FromHours(1), DispatcherPriority.Background, async (_, _) => await updates.CheckAsync(manual: false)).Start();
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Actualizaciones desde GitHub Releases; la instalación espera a que la cola esté parada.</summary>
    private UpdateService CreateUpdates(MainWindow window, QueueViewModel queueVm, ShellViewModel shell, Action shutdown)
    {
        var appDir = AppContext.BaseDirectory;
        var kind = InstallKinds.Detect(appDir, Environment.GetEnvironmentVariable("APPIMAGE"), Environment.GetEnvironmentVariable("APPDIR"),
            OperatingSystem.IsWindows(), File.Exists(Path.Combine(appDir, "uninstall", "install.json")),
            File.Exists(Path.Combine(appDir, InstallKinds.PortableMarker)));
        var downloads = Path.Combine(AppPaths.DataDir, "updates");
        // Descargas de una actualización anterior (ya instalada o abandonada): fuera. Un Setup.exe aún abierto se queda.
        try { if (Directory.Exists(downloads)) Directory.Delete(downloads, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        void Open(string url) => _ = window.Launcher.LaunchUriAsync(new Uri(url));
        bool Busy() => queueVm.IsRunning || queueVm.PostActionCountdown is not null || window.IsClosing;
        var updates = new UpdateService(
            new UpdateChecker(new HttpClient { Timeout = TimeSpan.FromMinutes(30) }), _settings, SaveSettings,
            typeof(App).Assembly.GetName().Version ?? new Version(0, 0, 0), System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier, kind,
            Busy,
            (info, file, resume) => Dispatcher.UIThread.Post(() =>
            {
                if (Busy()) return; // la cola arrancó entre medias: "Actualizar" reaprovecha la descarga
                SaveQueue();
                if (!UpdateInstaller.Install(file, kind, resume, shutdown)) Open(info.PageUrl);
            }),
            Open, downloads);
        queueVm.Idle += updates.OnQueueIdle;
        string? notified = null;
        updates.Changed += () => Dispatcher.UIThread.Post(() =>
        {
            if (updates.Latest is not { Available: true } latest || latest.Tag == notified) return;
            notified = latest.Tag;
            shell.Notice = Localizer.Instance.Translate($"update.notice|{latest.Tag}");
        });
        return updates;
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
            await queueVm.AutoStartAsync(); // al iniciar sesión: el horario y el uso del PC siguen mandando
            return;
        }
        var choice = await Dialogs.ChoiceAsync(window, l["dialog.resumeTitle"],
            string.Format(CultureInfo.InvariantCulture, l["dialog.resumeMessage"], pending), l["dialog.resume"], l["dialog.discard"]);
        if (choice == 0) await queueVm.StartAsync();
        else if (choice == 1) queueVm.DiscardPending();
    }

    /// <summary>Prueba real de la GPU en segundo plano (unos segundos); mientras tanto los modos GPU no se ofrecen.</summary>
    private Task DetectGpu(ProcessToolRunner tools) => Task.Run(async () =>
    {
        try
        {
            _gpu = await GpuProbe.DetectAsync(tools, GpuNames.Get(),
                Path.Combine(new SystemFileOps().TempDir(), $"gpu-probe-{Guid.NewGuid():N}.mkv"), CancellationToken.None);
        }
        catch (Exception)
        {
            _gpu = GpuCapabilities.None; // sin ffmpeg o error inesperado: solo CPU
        }
    });

    /// <summary>Aplica el tema; con la ventana a la vista y el fundido activo, el cambio se desvanece en vez de saltar.</summary>
    private void ApplyLook()
    {
        var mode = _appliedMode = EffectiveMode(DateTime.Now);
        // "Sistema" con modo por hora: claro u oscuro según la hora en vez de según el SO.
        var key = _settings.ThemeMode == "time" && _settings.Theme == VineThemes.SystemKey ? mode : _settings.Theme;
        void Apply() => _theme.Apply(key, mode, _settings.ThematicStyle, _settings.ThematicFont);
        if (_settings.FadeThemes && _window is { IsVisible: true } window) window.FadeThemeChange(Apply);
        else Apply();
    }

    /// <summary>Modo "time": claro entre DayStart y NightStart, oscuro el resto.</summary>
    private string EffectiveMode(DateTime now) => _settings.ThemeMode != "time" ? _settings.ThemeMode
        : TimeWindow.Contains(TimeOnly.FromDateTime(now), TimeWindow.Parse(_settings.DayStart) ?? new TimeOnly(8, 0),
            TimeWindow.Parse(_settings.NightStart) ?? new TimeOnly(20, 0)) ? "light" : "dark";

    private void Notify(string titleKey, string message, string tag)
    {
        if (string.IsNullOrWhiteSpace(_settings.NotifyUrl)) return;
        _ = Notifier.SendAsync(_settings.NotifyUrl, Localizer.Instance[titleKey], message, tag);
    }

    /// <summary>
    /// Icono en la bandeja: abrir y salir. Minimizar lo esconde ahí si el ajuste está activo; en Linux solo se minimiza
    /// (sin extensión de bandeja en GNOME la ventana quedaría inalcanzable).
    /// </summary>
    private TrayIcon CreateTray(MainWindow window)
    {
        var l = Localizer.Instance;
        var show = new NativeMenuItem(l["tray.show"]);
        var quit = new NativeMenuItem(l["tray.quit"]);
        var tray = new TrayIcon { Icon = window.Icon, ToolTipText = "Eikoma", Menu = new NativeMenu { show, quit } };
        l.LanguageChanged += () => { show.Header = l["tray.show"]; quit.Header = l["tray.quit"]; };
        void Show()
        {
            window.Show();
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }
        tray.Clicked += (_, _) => Show();
        show.Click += (_, _) => Show();
        quit.Click += (_, _) => { Show(); window.Close(); }; // pasa por la confirmación si la cola está en marcha
        TrayIcon.SetIcons(this, new TrayIcons { tray });
        var canHide = !OperatingSystem.IsLinux();
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.WindowStateProperty && window.WindowState == WindowState.Minimized && _settings.MinimizeToTray && canHide)
                window.Hide();
        };
        if (Program.Args.Contains("--tray"))
            window.Opened += (_, _) => { if (canHide) window.Hide(); else window.WindowState = WindowState.Minimized; };
        return tray;
    }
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
