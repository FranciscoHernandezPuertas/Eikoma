using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AbAv1Gui.Setup.Engine;
using AbAv1Gui.Setup.Engine.Installation;
using AbAv1Gui.Setup.Engine.Packaging;
using AbAv1Gui.Setup.Engine.Windows;

namespace AbAv1Gui.Setup;

public enum SetupPage { Welcome, Options, Prepare, Progress, Done, Error, UninstallConfirm, UninstallDone }

public sealed record LanguageOption(string Code, string Name);

public sealed record CheckItem(string Label, string Detail, bool Ok);

public sealed record StepItem(string Label, bool IsCurrent, bool IsDone);

/// <summary>
/// Estado del asistente. Solo orquesta: toda operación real la hace <see cref="SetupEngine"/>
/// en segundo plano y el progreso que se pinta es el que el motor informa.
/// </summary>
public sealed partial class SetupViewModel : ObservableObject
{
    private static readonly SetupPage[] InstallSteps =
        [SetupPage.Welcome, SetupPage.Options, SetupPage.Prepare, SetupPage.Progress, SetupPage.Done];

    private readonly SetupEngine _engine;
    private readonly SetupLog _log;
    private readonly SetupCommandLine _line;
    private readonly PackageManifest? _manifest;
    private readonly string? _uninstallerParking;
    private ExistingInstall? _existing;
    private Preflight? _preflight;
    private CancellationTokenSource? _cts;

    public SetupViewModel(SetupEngine engine, PackageReader? package, SetupCommandLine line, SetupMode mode,
        string? uninstallerParking, SetupLog log)
    {
        _engine = engine;
        _log = log;
        _line = line;
        _manifest = package?.Manifest;
        _uninstallerParking = uninstallerParking;
        IsUninstall = mode == SetupMode.Uninstall;
        _language = line.Language ?? SetupText.DetectLanguage();
        _t = SetupText.Load(_language);
        _installDirectory = line.Directory ?? Product.DefaultInstallDirectory;
        _desktopShortcut = line.DesktopShortcut ?? false;
        RequiredBytes = _manifest is null ? 0 : _manifest.TotalSize + (package?.HostLength ?? 0);
    }

    public bool IsUninstall { get; }
    public long RequiredBytes { get; }

    /// <summary>Código de salida del proceso (Cancelled hasta que algo termine).</summary>
    public int ExitCode { get; private set; } = (int)SetupExitCode.Cancelled;

    /// <summary>Lo aporta la vista (StorageProvider): el ViewModel no conoce ventanas.</summary>
    public Func<Task<string?>>? PickFolder { get; set; }

    public event Action? CloseRequested;

    public IReadOnlyList<LanguageOption> Languages { get; } =
    [
        new("en", "English"), new("es", "Español"), new("fr", "Français"),
        new("de", "Deutsch"), new("it", "Italiano"), new("ja", "日本語"),
    ];

    public ObservableCollection<CheckItem> Checks { get; } = [];
    public ObservableCollection<StepItem> Steps { get; } = [];

    [ObservableProperty] private SetupText _t;
    [ObservableProperty] private string _language;
    [ObservableProperty] private SetupPage _page = SetupPage.Welcome;
    [ObservableProperty] private string _installDirectory;
    [ObservableProperty] private bool _desktopShortcut;
    [ObservableProperty] private bool _launchAfter = true;
    [ObservableProperty] private string? _optionsError;
    [ObservableProperty] private bool _busy;
    [ObservableProperty] private double _progressValue;
    [ObservableProperty] private string _progressStage = "";
    [ObservableProperty] private string _progressFiles = "";
    [ObservableProperty] private bool _canCancel;
    [ObservableProperty] private string _errorMessage = "";
    [ObservableProperty] private string _errorDetails = "";
    [ObservableProperty] private bool _errorRolledBack;
    [ObservableProperty] private bool _canRetry;

    public LanguageOption SelectedLanguage
    {
        get => Languages.First(l => l.Code == Language);
        set { if (value is not null) Language = value.Code; }
    }

    public string Version => _manifest?.Version ?? _existing?.Version ?? "";
    public string WindowTitle => T[IsUninstall ? "uninstallWindowTitle" : "windowTitle"];
    public string WelcomeVersion => T.Format("welcomeVersion", ("version", Version), ("arch", _manifest?.Rid ?? ""));
    public string WelcomeContents => T.Format("welcomeContents", ("size", Size(RequiredBytes)));
    public string? ExistingNotice => _existing is null ? null
        : _existing.IsLegacyInno ? T.Format("welcomeMigration", ("current", _existing.Version))
        : T.Format("welcomeUpdate", ("current", _existing.Version), ("version", Version));
    public bool HasExistingNotice => ExistingNotice is not null;
    public bool FolderLocked => _existing is not null;
    public bool FolderEditable => !FolderLocked;
    public string RequiredSpace => T.Format("optionsRequired", ("size", Size(RequiredBytes)));
    public string AvailableSpace => T.Format("optionsAvailable", ("size", AvailableBytes() is { } free ? Size(free) : "—"));
    public string PrimaryInstallText => T[_existing is null ? "actionInstall" : "actionUpdate"];
    public string ProgressTitle => T[IsUninstall ? "progressUninstallTitle" : _existing is null ? "progressTitle" : "progressUpdateTitle"];
    public string DoneBody => T.Format("doneBody", ("version", Version));
    public string UninstallBody => T.Format("uninstallBody", ("version", Version), ("path", _existing?.Directory ?? ""));
    public string UninstallKeepData => T.Format("uninstallKeepData", ("path", Product.UserDataDirectory));
    public string LogLine => T.Format("errorLog", ("path", _log.Path ?? "—"));
    public bool HasLog => _log.Path is not null;
    public bool ShowRail => !IsUninstall;

    public bool IsWelcome => Page == SetupPage.Welcome;
    public bool IsOptions => Page == SetupPage.Options;
    public bool IsPrepare => Page == SetupPage.Prepare;
    public bool IsProgress => Page == SetupPage.Progress;
    public bool IsDone => Page == SetupPage.Done;
    public bool IsError => Page == SetupPage.Error;
    public bool IsUninstallConfirm => Page == SetupPage.UninstallConfirm;
    public bool IsUninstallDone => Page == SetupPage.UninstallDone;

    /// <summary>Primera carga: detecta la instalación existente y, en /SILENT, arranca sin asistente.</summary>
    public async Task StartAsync()
    {
        try
        {
            _existing = await Task.Run(_engine.DetectExisting);
        }
        catch (Exception ex)
        {
            _log.Warn($"No se pudo leer la instalación existente: {ex.Message}");
        }
        if (_existing is not null && _line.Directory is null) InstallDirectory = _existing.Directory;
        if (_existing is not null && _line.DesktopShortcut is null) DesktopShortcut = _existing.DesktopShortcut;

        if (IsUninstall)
        {
            if (_existing is null || _existing.IsLegacyInno)
                ShowError(new SetupException(SetupExitCode.NotInstalled, "AB-AV1 GUI no está instalado con este instalador."));
            else
                Page = SetupPage.UninstallConfirm;
        }
        RefreshTexts();

        if (!_line.Silent || Page == SetupPage.Error) return;
        Page = SetupPage.Progress;
        if (IsUninstall) await UninstallAsync();
        else if (await PrepareAsync()) await InstallAsync();
    }

    [RelayCommand]
    private void Next()
    {
        OptionsError = null;
        Page = SetupPage.Options;
    }

    [RelayCommand]
    private void Back() => Page = Page switch
    {
        SetupPage.Options => SetupPage.Welcome,
        SetupPage.Prepare => SetupPage.Options,
        _ => Page,
    };

    [RelayCommand]
    private async Task BrowseAsync()
    {
        if (PickFolder is null || FolderLocked) return;
        var picked = await PickFolder();
        if (string.IsNullOrEmpty(picked)) return;
        // Carpeta vacía: se usa tal cual; si no, una subcarpeta propia (nunca se mezcla con ficheros ajenos).
        InstallDirectory = Directory.Exists(picked) && Directory.EnumerateFileSystemEntries(picked).Any()
            ? Path.Combine(picked, Product.DisplayName)
            : picked;
    }

    [RelayCommand]
    private async Task ReviewAsync()
    {
        if (await PrepareAsync()) Page = SetupPage.Prepare;
    }

    [RelayCommand]
    private Task InstallAsync() => RunAsync(SetupPage.Done, (progress, ct) =>
    {
        if (_line.UpdateOnly && _preflight!.Existing is null)
            throw new SetupException(SetupExitCode.NotInstalled, "/UPDATE: no hay ninguna instalación que actualizar.");
        _engine.Install(_preflight!, DesktopShortcut, progress, ct);
    }, cancellable: true);

    [RelayCommand]
    private Task UninstallAsync() => RunAsync(SetupPage.UninstallDone,
        (progress, ct) => _engine.Uninstall(_line.Directory, _uninstallerParking, progress, ct), cancellable: false);

    [RelayCommand]
    private void Cancel()
    {
        if (Busy)
        {
            _cts?.Cancel();
            return;
        }
        ExitCode = (int)SetupExitCode.Cancelled;
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void Close() => CloseRequested?.Invoke();

    [RelayCommand]
    private void Retry()
    {
        CanRetry = false;
        Page = IsUninstall ? SetupPage.UninstallConfirm : SetupPage.Options;
    }

    [RelayCommand]
    private void Finish()
    {
        if (Page == SetupPage.Done && LaunchAfter && _preflight is not null) AppLauncher.Launch(_preflight.Directory, null, _log);
        CloseRequested?.Invoke();
    }

    [RelayCommand]
    private void OpenLog()
    {
        if (_log.Path is null) return;
        try { Process.Start(new ProcessStartInfo(_log.Path) { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) { _log.Warn($"No se pudo abrir el log: {ex.Message}"); }
    }

    /// <summary>¿Se puede cerrar la ventana ahora? Durante el commit no: el motor no es interrumpible.</summary>
    public bool TryClose()
    {
        if (!Busy) return true;
        if (CanCancel) _cts?.Cancel();
        return false;
    }

    private async Task<bool> PrepareAsync()
    {
        OptionsError = null;
        Busy = true;
        try
        {
            var directory = InstallDirectory;
            _preflight = await Task.Run(() => _engine.Prepare(directory));
            BuildChecks(_preflight);
            return true;
        }
        catch (SetupException ex) when (!_line.Silent && ex.Code is SetupExitCode.InvalidArguments or SetupExitCode.AccessDenied
                                            or SetupExitCode.InsufficientSpace or SetupExitCode.AlreadyInstalled)
        {
            _log.Warn($"Carpeta rechazada: {ex.Message}");
            OptionsError = T["optionsError" + ex.Code] + "\n" + ex.Message;
            Page = SetupPage.Options;
            return false;
        }
        catch (Exception ex)
        {
            _log.Error($"Comprobaciones previas fallidas: {ex}");
            ShowError(ex);
            return false;
        }
        finally
        {
            Busy = false;
        }
    }

    private async Task RunAsync(SetupPage success, Action<IProgress<SetupProgress>, CancellationToken> work, bool cancellable)
    {
        using var cts = new CancellationTokenSource();
        _cts = cts;
        Busy = true;
        CanCancel = cancellable;
        ProgressValue = 0;
        ProgressFiles = "";
        ProgressStage = T["stagePreparing"];
        Page = SetupPage.Progress;
        var progress = new Progress<SetupProgress>(OnProgress);
        try
        {
            await Task.Run(() => work(progress, cts.Token));
            ProgressValue = 100;
            ExitCode = (int)SetupExitCode.Success;
            Page = success;
            if (_line.Silent)
            {
                if (_line.Relaunch && success == SetupPage.Done && _preflight is not null) AppLauncher.Launch(_preflight.Directory, _line.RelaunchResume ? "--resume" : null, _log);
                CloseRequested?.Invoke();
            }
        }
        catch (Exception ex)
        {
            _log.Error($"Operación fallida: {ex}");
            ShowError(ex);
        }
        finally
        {
            Busy = false;
            CanCancel = false;
            _cts = null;
        }
    }

    private void OnProgress(SetupProgress p)
    {
        // Pesos por fase sobre datos reales del motor: extraer domina; mover y registrar son rápidos.
        var fraction = p.Total > 0 ? (double)p.Done / p.Total : 0;
        ProgressValue = p.Stage switch
        {
            SetupStage.Extracting => fraction * 85,
            SetupStage.ClosingApp => IsUninstall ? 0 : 85,
            SetupStage.Committing => 85 + fraction * 12,
            SetupStage.Registering => 98,
            SetupStage.Removing => fraction * 100,
            _ => ProgressValue,
        };
        if (p.Stage is not SetupStage.Extracting) CanCancel = false;
        ProgressStage = T["stage" + p.Stage];
        ProgressFiles = p.TotalFiles > 0 ? T.Format("progressFiles", ("done", p.Files), ("total", p.TotalFiles)) : "";
    }

    private void ShowError(Exception ex)
    {
        var code = SetupException.Classify(ex);
        ExitCode = (int)code;
        ErrorMessage = T["error" + code];
        ErrorDetails = ex is SetupException { InnerException: { } inner } ? $"{ex.Message}\n\n{inner.GetType().Name}: {inner.Message}" : ex.Message;
        ErrorRolledBack = ex is SetupException { RolledBack: true };
        CanRetry = code is SetupExitCode.FilesInUse or SetupExitCode.InsufficientSpace or SetupExitCode.AccessDenied
            or SetupExitCode.UninstallFailed || code is SetupExitCode.Error or SetupExitCode.UpdateFailed && ErrorRolledBack;
        Page = SetupPage.Error;
        if (_line.Silent && _line.SuppressMessageBoxes) CloseRequested?.Invoke();
    }

    private void BuildChecks(Preflight preflight)
    {
        Checks.Clear();
        Checks.Add(new CheckItem(T["checkSystem"], Environment.OSVersion.VersionString, true));
        Checks.Add(new CheckItem(T["checkPackage"], T.Format("checkPackageDetail", ("count", _manifest?.Files.Count ?? 0)), true));
        Checks.Add(new CheckItem(T["checkSpace"], $"{Size(preflight.RequiredBytes)} / {Size(preflight.AvailableBytes)}", true));
        Checks.Add(new CheckItem(T["checkPermissions"], preflight.Directory, true));
        Checks.Add(new CheckItem(T["checkPrevious"], preflight.Existing is null
            ? T["checkPreviousNone"]
            : T.Format("checkPreviousFound", ("version", preflight.Existing.Version), ("path", preflight.Existing.Directory)), true));
        if (preflight.AppRunning) Checks.Add(new CheckItem(T["checkRunning"], T["checkRunningDetail"], false));
    }

    partial void OnLanguageChanged(string value)
    {
        T = SetupText.Load(value);
        _log.Info($"Idioma: {value}");
        RefreshTexts();
    }

    partial void OnPageChanged(SetupPage value)
    {
        foreach (var name in new[] { nameof(IsWelcome), nameof(IsOptions), nameof(IsPrepare), nameof(IsProgress), nameof(IsDone),
                     nameof(IsError), nameof(IsUninstallConfirm), nameof(IsUninstallDone) })
            OnPropertyChanged(name);
        RebuildSteps();
    }

    partial void OnInstallDirectoryChanged(string value) => OnPropertyChanged(nameof(AvailableSpace));

    private void RefreshTexts()
    {
        foreach (var name in new[] { nameof(SelectedLanguage), nameof(WindowTitle), nameof(WelcomeVersion), nameof(WelcomeContents),
                     nameof(ExistingNotice), nameof(HasExistingNotice), nameof(FolderLocked), nameof(FolderEditable), nameof(RequiredSpace),
                     nameof(AvailableSpace), nameof(PrimaryInstallText), nameof(ProgressTitle), nameof(DoneBody), nameof(UninstallBody),
                     nameof(UninstallKeepData), nameof(LogLine), nameof(Version) })
            OnPropertyChanged(name);
        if (_preflight is not null) BuildChecks(_preflight);
        RebuildSteps();
    }

    private void RebuildSteps()
    {
        Steps.Clear();
        if (IsUninstall) return;
        var current = Array.IndexOf(InstallSteps, Page is SetupPage.Error ? SetupPage.Progress : Page);
        string[] keys = ["stepWelcome", "stepOptions", "stepPrepare", "stepInstall", "stepDone"];
        for (var i = 0; i < keys.Length; i++)
            Steps.Add(new StepItem(T[keys[i]], i == current, i < current));
    }

    private long? AvailableBytes()
    {
        try
        {
            var root = Path.GetPathRoot(InstallDirectory);
            return string.IsNullOrEmpty(root) ? null : new DriveInfo(root).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string Size(long bytes) => bytes >= 1024L * 1024 * 1024
        ? $"{bytes / (1024d * 1024 * 1024):0.0} GB"
        : $"{bytes / (1024d * 1024):0} MB";
}
