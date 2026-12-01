using System.Collections.ObjectModel;
using System.Globalization;
using AbAv1Gui.Core.Automation;
using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Naming;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Runner;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbAv1Gui.Desktop.ViewModels;

public sealed record ChartPoint(double Crf, double Vmaf);

public sealed partial class QueueRowViewModel(QueueItem item) : ObservableObject
{
    public QueueItem Item { get; } = item;
    public string Name => Path.GetFileName(Item.SourcePath);
    public string Folder => Path.GetDirectoryName(Item.SourcePath) ?? "";
    public bool CanCompare => Item is { State: ItemState.Done, OutputPath: not null };

    [ObservableProperty] private ItemState _state = item.State;
    [ObservableProperty] private string _stateText = "";
    [ObservableProperty] private string _icon = "";
    [ObservableProperty] private string _detail = "";

    public void Refresh()
    {
        State = Item.State;
        OnPropertyChanged(nameof(CanCompare));
        StateText = Localizer.Instance[$"state.{Item.State}"];
        Icon = Item.State switch
        {
            ItemState.Done => "✓",
            ItemState.Failed => "✕",
            ItemState.Skipped or ItemState.NotWorth => "–",
            ItemState.Pending => "○",
            _ => "●",
        };
        var parts = new List<string>();
        if (Item.Reason is not null) parts.Add(Localizer.Instance.Translate(Item.Reason));
        parts.Add(Item.OutputSize is { } output
            ? $"{Bytes(Item.SourceSize)} → {Bytes(output)} ({Math.Round(100.0 * output / Math.Max(1, Item.SourceSize))} %)"
            : Bytes(Item.SourceSize));
        if (Item.FoundCrf is { } crf && Item.State != ItemState.Done)
            parts.Add($"{(Item.Encoder is null ? "CRF" : "QP")} {crf.ToString(CultureInfo.InvariantCulture)}");
        Detail = string.Join(" · ", parts);
    }

    public static string Duration(double seconds) => TimeSpan.FromSeconds(seconds) is var t && t.TotalHours >= 1
        ? $"{(int)t.TotalHours} h {t.Minutes:00} min"
        : $"{Math.Max(1, (int)Math.Round(t.TotalMinutes))} min";

    public static string Bytes(long bytes) => bytes switch
    {
        >= 1L << 30 => $"{bytes / (double)(1L << 30):0.00} GB",
        >= 1L << 20 => $"{bytes / (double)(1L << 20):0.0} MB",
        _ => $"{bytes / 1024.0:0} KB",
    };
}

/// <summary>
/// Página Cola. Todo lo que hace la UI pasa por aquí; el reloj, la ejecución de la acción final y
/// el paso al hilo de UI se inyectan para poder probarla sin apagar el equipo.
/// </summary>
public sealed partial class QueueViewModel : ObservableObject
{
    private const int PostActionSeconds = 60;

    private readonly EncodeQueue _queue;
    private readonly Func<AppSettings> _settings;
    private readonly Action _persist;
    private readonly Action<PostQueueAction> _executePower;
    private readonly Func<TimeSpan, Task> _delay;
    private readonly Action<Action> _ui;
    private CancellationTokenSource? _cts;
    private bool _postCancelled;
    private bool _queueFinished;
    private int _finishedThisRun;
    private Guid? _currentId;
    /// <summary>Se espera antes de arrancar la cola (detección de GPU): un archivo en modo GPU no debe fallar por llegar antes.</summary>
    private readonly Func<Task>? _ready;

    public QueueViewModel(EncodeQueue queue, Func<AppSettings> settings, IToolRunner tools, IFileOps files, Action persist,
        Action<PostQueueAction> executePower, Func<TimeSpan, Task> delay, Action<Action> ui,
        Func<GpuCapabilities>? gpu = null, Func<Task>? ready = null)
    {
        _ready = ready;
        _queue = queue;
        _settings = settings;
        _persist = persist;
        _executePower = executePower;
        _delay = delay;
        _ui = ui;
        Runner = new QueueRunner(queue, settings, tools, files, persist, gpu);
        Runner.ItemChanged += item => _ui(() => OnItemChanged(item));
        Runner.Event += (item, e) => _ui(() => OnEvent(item, e));
        Runner.QueueFinished += () => _queueFinished = true;
        Runner.ItemChanged += item => { if (item.IsTerminal) _finishedThisRun++; };
        Localizer.Instance.LanguageChanged += () => _ui(RefreshTexts);
        RefreshTexts();
    }

    public QueueRunner Runner { get; }
    public AppSettings Settings => _settings();
    public ObservableCollection<QueueRowViewModel> Items { get; } = new();
    public ObservableCollection<ChartPoint> ChartPoints { get; } = new();

    /// <summary>Aviso para el usuario (texto ya traducido).</summary>
    public event Action<string>? Notice;
    /// <summary>La acción final es "cerrar la app".</summary>
    public event Action? CloseRequested;
    /// <summary>Se cambió algo de AppSettings desde esta página (acción final).</summary>
    public event Action? SettingsChanged;

    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _isHardPaused;
    [ObservableProperty] private bool _pauseAfterCurrentRequested;
    [ObservableProperty] private string? _currentName;
    [ObservableProperty] private string _currentStatus = "";
    [ObservableProperty] private int _percent;
    [ObservableProperty] private string _speed = "";
    [ObservableProperty] private string _currentQuality = "";
    [ObservableProperty] private double _targetVmaf = 95;
    [ObservableProperty] private int _totalDone;
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private string _savedText = "";
    [ObservableProperty] private int? _postActionCountdown;
    [ObservableProperty] private string _chartAxis = "CRF";
    [ObservableProperty] private bool _isEstimating;
    [ObservableProperty] private string _estimateText = "";

    [ObservableProperty] private IReadOnlyList<Choice<PostQueueAction>> _postActionChoices = [];

    public Choice<PostQueueAction>? SelectedPostAction
    {
        get => PostActionChoices.FirstOrDefault(c => c.Value == _settings().PostAction);
        set
        {
            if (value is null || _settings().PostAction == value.Value) return;
            _settings().PostAction = value.Value;
            OnPropertyChanged();
            SettingsChanged?.Invoke();
        }
    }

    public string TotalText => string.Format(CultureInfo.InvariantCulture, Localizer.Instance["queue.total"], TotalDone, TotalCount, SavedText);
    public string TargetText => string.Format(CultureInfo.InvariantCulture, Localizer.Instance["queue.target"], TargetVmaf);
    public string PostCountdownText => PostActionCountdown is { } s
        ? string.Format(CultureInfo.InvariantCulture, Localizer.Instance["queue.postCountdown"], Localizer.Instance[$"post.{_settings().PostAction}"], s)
        : "";

    partial void OnPostActionCountdownChanged(int? value) => OnPropertyChanged(nameof(PostCountdownText));
    partial void OnTargetVmafChanged(double value) => OnPropertyChanged(nameof(TargetText));
    partial void OnSavedTextChanged(string value) => OnPropertyChanged(nameof(TotalText));

    private void RefreshTexts()
    {
        PostActionChoices = Enum.GetValues<PostQueueAction>().Where(PowerActions.IsSupported)
            .Select(a => new Choice<PostQueueAction>(a, Localizer.Instance[$"post.{a}"])).ToList();
        OnPropertyChanged(nameof(SelectedPostAction));
        OnPropertyChanged(nameof(TotalText));
        OnPropertyChanged(nameof(TargetText));
        Refresh();
    }

    public void Refresh()
    {
        Items.Clear();
        foreach (var item in _queue.Items)
        {
            var row = new QueueRowViewModel(item);
            row.Refresh();
            Items.Add(row);
        }
        UpdateTotals();
    }

    /// <returns>Cuántos archivos nuevos entraron en la cola.</returns>
    public int AddFiles(IEnumerable<string> paths)
    {
        var before = _queue.Items.Count;
        foreach (var path in paths)
        {
            if (Directory.Exists(path)) { AddFolder(path); continue; }
            if (!File.Exists(path) || !LibraryScanner.VideoExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)
                || LibraryScanner.IsGeneratedOutput(Path.GetFileName(path))) continue;
            _queue.Add(path, Path.GetDirectoryName(Path.GetFullPath(path))!, ProfileRules.For(path, _settings()), new FileInfo(path).Length);
        }
        _persist();
        Refresh();
        return _queue.Items.Count - before;
    }

    public void AddFolder(string folder)
    {
        // Las salidas también cuentan: con una plantilla propia el escáner no las reconoce por el nombre.
        var done = _queue.Items.Where(i => i.State == ItemState.Done)
            .SelectMany(i => new[] { i.SourcePath, i.OutputPath }).OfType<string>().ToHashSet();
        foreach (var path in LibraryScanner.Scan(folder, done))
            _queue.Add(path, folder, ProfileRules.For(path, _settings()), new FileInfo(path).Length);
        _persist();
        Refresh();
    }

    /// <summary>"Iniciar" del usuario: manda sobre el horario y el uso del PC hasta que esta ejecución termine.</summary>
    [RelayCommand]
    public Task StartAsync() => RunAsync(estimateOnly: false, byUser: true);

    /// <summary>Arranque por el horario, las carpetas vigiladas o --resume: el horario puede pausarlo.</summary>
    public Task AutoStartAsync() => RunAsync(estimateOnly: false, byUser: false);

    /// <summary>Busca el CRF de los pendientes sin convertir: cuánto espacio y tiempo se ahorraría.</summary>
    [RelayCommand]
    public Task EstimateAsync() => RunAsync(estimateOnly: true, byUser: true);

    /// <summary>El usuario inició o reanudó a mano: la automatización no pausa esta ejecución.</summary>
    public bool UserOverride { get; private set; }

    /// <summary>El usuario detuvo o pidió parar tras el actual: los vídeos vigilados no la vuelven a arrancar.</summary>
    public bool StoppedByUser { get; private set; }

    private bool _runnerActive;
    private string? _statusBeforeAutoPause;

    private async Task RunAsync(bool estimateOnly, bool byUser)
    {
        if (IsRunning) return;
        IsRunning = true;
        IsEstimating = estimateOnly;
        PausedByAutomation = false;
        UserOverride = byUser;
        StoppedByUser = false;
        var needsGpu = _queue.Items.Any(i => i.State == ItemState.Pending
            && (i.Profile.Mode != EncodeMode.Av1Cpu || i.Profile.Decode == DecodeMode.Gpu));
        if (_ready is not null && needsGpu) await _ready();
        IsHardPaused = false;
        _queueFinished = false;
        _finishedThisRun = 0;
        _cts = new CancellationTokenSource();
        try
        {
            _runnerActive = true;
            await Runner.RunAsync(_cts.Token, estimateOnly);
        }
        finally
        {
            _runnerActive = false;
            IsRunning = false;
            IsEstimating = false;
            PausedByAutomation = false;
            UserOverride = false;
            PauseAfterCurrentRequested = false;
            CurrentStatus = Localizer.Instance[Runner.IsPaused ? "queue.paused" : "queue.idle"];
            Refresh();
        }
        // "Iniciar" con la cola vacía no debe apagar el equipo: solo si esta ejecución terminó algo.
        var postActionRan = false;
        if (_queueFinished && _finishedThisRun > 0 && !estimateOnly)
        {
            Notice?.Invoke(string.Format(CultureInfo.InvariantCulture, Localizer.Instance["queue.finished"], SavedText));
            Completed?.Invoke();
            if (_settings().PostAction != PostQueueAction.None) postActionRan = await RunPostActionAsync(_settings().PostAction);
        }
        if (!postActionRan) Idle?.Invoke();
    }

    /// <summary>La cola terminó todo lo pendiente (no al pausar, detener ni estimar).</summary>
    public event Action? Completed;

    public bool HasPending => _queue.Items.Any(i => i.State == ItemState.Pending);

    /// <summary>La pausa actual la puso el horario o el uso del PC: la automatización la quitará.</summary>
    public bool PausedByAutomation { get; private set; }

    /// <summary>Pausa inmediata desde la automatización (horario o uso del PC).</summary>
    public void AutoPause()
    {
        // Mientras se espera la detección de GPU el runner aún no corre: su RunAsync deshará IsPaused y no los procesos.
        if (!_runnerActive || IsHardPaused) return;
        Runner.PauseNow();
        IsHardPaused = true;
        PausedByAutomation = true;
        _statusBeforeAutoPause = CurrentStatus;
        CurrentStatus = Localizer.Instance["queue.autoPaused"];
    }

    public void AutoResume()
    {
        if (!PausedByAutomation) return;
        PausedByAutomation = false;
        Runner.ResumeNow();
        IsHardPaused = false;
        if (_statusBeforeAutoPause is { } status) CurrentStatus = status;
    }

    /// <summary>
    /// La cola se paró y no hay acción final en curso ni ejecutada: momento seguro para actualizar. No salta
    /// si se apagó, suspendió o cerró: la actualización espera a la siguiente parada.
    /// </summary>
    public event Action? Idle;

    [RelayCommand]
    private void PauseAfterCurrent()
    {
        Runner.PauseAfterCurrent = true;
        PauseAfterCurrentRequested = true;
        StoppedByUser = true;
    }

    [RelayCommand]
    private void TogglePause()
    {
        if (IsHardPaused) Runner.ResumeNow(); else Runner.PauseNow();
        IsHardPaused = Runner.IsPaused;
        if (!IsHardPaused)
        {
            UserOverride = true; // reanudó a mano: el horario y el uso del PC no lo pausan hasta que acabe esta ejecución
            if (PausedByAutomation && _statusBeforeAutoPause is { } status) CurrentStatus = status;
        }
        PausedByAutomation = false; // la decisión del usuario manda
    }

    [RelayCommand]
    public void Stop()
    {
        StoppedByUser = true;
        if (IsHardPaused) TogglePause(); // un proceso suspendido no puede morir limpio en todos los SO
        _cts?.Cancel();
    }

    [RelayCommand]
    private void RetryFailed()
    {
        _queue.RetryFailed();
        _persist();
        Refresh();
    }

    [RelayCommand]
    private void ClearFinished()
    {
        _queue.Items.RemoveAll(i => i.IsTerminal);
        _persist();
        Refresh();
    }

    [RelayCommand]
    private void Remove(QueueRowViewModel row)
    {
        if (row.Item.Id == _currentId && IsRunning) return;
        _queue.Items.Remove(row.Item);
        _persist();
        Refresh();
    }

    [RelayCommand]
    private void MoveUp(QueueRowViewModel row) => MoveBy(row, -1);

    [RelayCommand]
    private void MoveDown(QueueRowViewModel row) => MoveBy(row, +1);

    [RelayCommand]
    public void CancelPostAction() => _postCancelled = true;

    /// <summary>Quita los pendientes (opción "Descartar" al abrir con una cola a medias).</summary>
    public void DiscardPending()
    {
        _queue.Items.RemoveAll(i => i.State == ItemState.Pending);
        _persist();
        Refresh();
    }

    private void MoveBy(QueueRowViewModel row, int delta)
    {
        _queue.Move(row.Item.Id, _queue.Items.IndexOf(row.Item) + delta);
        _persist();
        Refresh();
    }

    /// <returns>true si la acción se ejecutó; false si se canceló en la cuenta atrás.</returns>
    private async Task<bool> RunPostActionAsync(PostQueueAction action)
    {
        _postCancelled = false;
        for (var left = PostActionSeconds; left > 0; left--)
        {
            PostActionCountdown = left;
            await _delay(TimeSpan.FromSeconds(1));
            if (_postCancelled) { PostActionCountdown = null; return false; }
        }
        PostActionCountdown = null;
        if (action == PostQueueAction.CloseApp) CloseRequested?.Invoke();
        else _executePower(action);
        return true;
    }

    private void OnItemChanged(QueueItem item)
    {
        // Un archivo reanudado con CRF va directo a Codificando: también pasa a ser el actual.
        if (item.State is ItemState.Searching or ItemState.Encoding or ItemState.Verifying && _currentId != item.Id)
        {
            _currentId = item.Id;
            ChartPoints.Clear();
            Percent = 0;
            Speed = "";
            CurrentName = Path.GetFileName(item.SourcePath);
        }
        TargetVmaf = item.TargetVmaf;
        ChartAxis = item.Encoder is null ? "CRF" : "QP";
        CurrentStatus = Localizer.Instance[$"state.{item.State}"];
        if (item.FoundCrf is { } crf)
            CurrentQuality = string.Format(CultureInfo.InvariantCulture, Localizer.Instance["queue.quality"], ChartAxis, crf, item.FoundVmaf ?? 0,
                Math.Round(item.PredictedPercent ?? 0));
        Items.FirstOrDefault(r => r.Item.Id == item.Id)?.Refresh();
        UpdateTotals();
    }

    private void OnEvent(QueueItem item, AbAv1Event e)
    {
        switch (e)
        {
            case SampleDone s:
                ChartPoints.Add(new ChartPoint(s.Crf, s.Vmaf));
                break;
            case EncodeProgress p:
                Percent = p.Percent;
                Speed = $"{p.Fps:0} fps · ETA {p.Eta}";
                break;
            case EncodeDone:
                Percent = 100;
                break;
        }
    }

    private void UpdateTotals()
    {
        TotalCount = _queue.Items.Count;
        TotalDone = _queue.Items.Count(i => i.State == ItemState.Done);
        var saved = _queue.Items.Where(i => i is { State: ItemState.Done, OutputSize: not null })
            .Sum(i => i.SourceSize - i.OutputSize!.Value);
        SavedText = QueueRowViewModel.Bytes(Math.Max(0, saved));
        OnPropertyChanged(nameof(TotalText));

        var estimated = _queue.Items.Where(i => i is { State: ItemState.Pending, PredictedPercent: not null }).ToList();
        var seconds = estimated.Sum(i => i.PredictedSeconds ?? 0);
        EstimateText = estimated.Count == 0 ? "" : Localizer.Instance.Translate(string.Join('|', "queue.estimateResult", estimated.Count,
            QueueRowViewModel.Bytes((long)estimated.Sum(i => i.SourceSize * Math.Max(0, 1 - i.PredictedPercent!.Value / 100))),
            seconds > 0 ? Localizer.Instance.Translate($"queue.estimateTime|{QueueRowViewModel.Duration(seconds)}") : ""));
    }
}
