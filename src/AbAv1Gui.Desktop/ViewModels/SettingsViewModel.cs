using System.Collections.ObjectModel;
using System.Globalization;
using AbAv1Gui.Core.Automation;
using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbAv1Gui.Desktop.ViewModels;

/// <summary>Muestra de la galería de temas: fondo, franja de tarjeta y punto de primario del tema.</summary>
public sealed partial class ThemeSwatch(string key, string name, string icon, IBrush background, IBrush card, IBrush primary, bool isSelected)
    : ObservableObject
{
    public string Key { get; } = key;
    public string Name { get; } = name;
    public string Icon { get; } = icon;
    public IBrush Background { get; } = background;
    public IBrush Card { get; } = card;
    public IBrush Primary { get; } = primary;

    /// <summary>Nombre para el lector de pantalla: el borde de selección no se anuncia.</summary>
    public string AccessibleName => IsSelected ? $"{Name}, {Localizer.Instance["settings.themeSelected"]}" : Name;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(AccessibleName))] private bool _isSelected = isSelected;
}
public sealed record ThemeGroup(string Title, IReadOnlyList<ThemeSwatch> Themes);
public sealed record Choice<T>(T Value, string Display) { public override string ToString() => Display; }
public sealed record FolderProfileRow(FolderProfile Profile, string Summary);

/// <summary>Página Ajustes: cada cambio se guarda al momento; tema e idioma se aplican en vivo.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppSettings _s;
    private readonly Action _save;
    private readonly Action _applyLook;
    private readonly Func<GpuCapabilities?> _gpu;
    private readonly Func<Task>? _redetect;

    /// <param name="gpu">Capacidades detectadas; null mientras se detectan.</param>
    public SettingsViewModel(AppSettings settings, Action save, Action applyLook, Func<GpuCapabilities?>? gpu = null, Func<Task>? redetect = null)
    {
        _s = settings;
        _save = save;
        _applyLook = applyLook;
        _gpu = gpu ?? (() => GpuCapabilities.None);
        _redetect = redetect;
        RefreshTexts();
        Localizer.Instance.LanguageChanged += RefreshTexts;
    }

    [ObservableProperty] private IReadOnlyList<ThemeGroup> _themeGroups = [];
    [ObservableProperty] private IReadOnlyList<Choice<string>> _thematicStyles = [];
    [ObservableProperty] private IReadOnlyList<Choice<string>> _thematicFonts = [];
    [ObservableProperty] private IReadOnlyList<Choice<string>> _themeModes = [];
    [ObservableProperty] private IReadOnlyList<Choice<ProcessPriority>> _priorities = [];
    [ObservableProperty] private IReadOnlyList<Choice<FloorExhaustedAction>> _floorActions = [];
    [ObservableProperty] private string _toolVersions = "";
    [ObservableProperty] private IReadOnlyList<Choice<EncodeMode>> _modes = [];
    [ObservableProperty] private IReadOnlyList<Choice<DecodeMode>> _decodeModes = [];
    [ObservableProperty] private string _gpuInfo = "";
    [ObservableProperty] private string _modeWarning = "";

    // ── GPU ──
    public Choice<EncodeMode>? SelectedMode
    {
        get => Modes.FirstOrDefault(m => m.Value == _s.Profile.Mode);
        set { if (value is not null && value.Value != _s.Profile.Mode) { SetProfile(_s.Profile with { Mode = value.Value }); RefreshGpu(); } }
    }

    public Choice<DecodeMode>? SelectedDecode
    {
        get => DecodeModes.FirstOrDefault(m => m.Value == _s.Profile.Decode);
        set { if (value is not null && value.Value != _s.Profile.Decode) SetProfile(_s.Profile with { Decode = value.Value }); }
    }

    [RelayCommand]
    private async Task RedetectAsync()
    {
        if (_redetect is null) return;
        GpuInfo = Localizer.Instance["settings.detecting"];
        await _redetect();
        RefreshGpu();
    }

    /// <summary>Modos y avisos según lo detectado. Se mantiene el modo guardado aunque ya no esté disponible (el runner lo explica).</summary>
    public void RefreshGpu()
    {
        var l = Localizer.Instance;
        var caps = _gpu();
        var known = caps ?? GpuCapabilities.None;
        Modes = Enum.GetValues<EncodeMode>().Where(m => known.Supports(m) || m == _s.Profile.Mode)
            .Select(m => new Choice<EncodeMode>(m, l[$"settings.mode{m}"])).ToList();
        DecodeModes = Enum.GetValues<DecodeMode>().Where(d => d == DecodeMode.Cpu || known.Decoder is not null || d == _s.Profile.Decode)
            .Select(d => new Choice<DecodeMode>(d, l[$"settings.decode{d}"])).ToList();
        string Join(IEnumerable<string> items) => items.Any() ? string.Join(", ", items) : l["settings.none"];
        GpuInfo = caps is null
            ? l["settings.detecting"]
            : string.Format(System.Globalization.CultureInfo.InvariantCulture, l["settings.gpuSummary"],
                Join(caps.AdapterNames), Join(caps.Encoders), caps.Decoder ?? l["settings.none"]);
        var encoder = known.Pick(_s.Profile.Mode);
        ModeWarning = _s.Profile.Mode switch
        {
            EncodeMode.Av1Gpu => l["settings.warnAv1Gpu"],
            EncodeMode.HevcGpu => l["settings.warnHevcGpu"] + (encoder?.EndsWith("_amf", StringComparison.Ordinal) == true ? " " + l["settings.warnAmf"] : ""),
            _ => "",
        };
        OnPropertyChanged(nameof(SelectedMode));
        OnPropertyChanged(nameof(SelectedDecode));
    }

    public IReadOnlyList<Choice<string>> Languages { get; } = [new("es", "Español"), new("en", "English")];

    // ── Perfil ──
    public decimal Preset { get => _s.Profile.Preset; set => SetProfile(_s.Profile with { Preset = (int)value }); }
    public decimal MinVmaf { get => (decimal)_s.Profile.MinVmaf; set => SetProfile(_s.Profile with { MinVmaf = (double)value }); }
    public decimal MaxEncodedPercent { get => _s.Profile.MaxEncodedPercent; set => SetProfile(_s.Profile with { MaxEncodedPercent = (int)value }); }
    public decimal VmafFloorDelta { get => (decimal)_s.Profile.VmafFloorDelta; set => SetProfile(_s.Profile with { VmafFloorDelta = (double)value }); }
    public decimal FilmGrain { get => _s.Profile.FilmGrain; set => SetProfile(_s.Profile with { FilmGrain = (int)value }); }
    public bool AudioOpus { get => _s.Profile.Audio == AudioMode.Opus; set => SetProfile(_s.Profile with { Audio = value ? AudioMode.Opus : AudioMode.Copy }); }
    public bool DownmixStereo { get => _s.Profile.DownmixStereo; set => SetProfile(_s.Profile with { DownmixStereo = value }); }
    public Choice<FloorExhaustedAction>? FloorAction
    {
        get => FloorActions.FirstOrDefault(c => c.Value == _s.Profile.OnFloorExhausted);
        set { if (value is not null) SetProfile(_s.Profile with { OnFloorExhausted = value.Value }); }
    }

    // ── Salida ──
    public string OutputTemplate { get => _s.OutputTemplate; set => Set(() => _s.OutputTemplate = string.IsNullOrWhiteSpace(value) ? new AppSettings().OutputTemplate : value); }
    public bool Mirror { get => _s.Destination == OutputDestination.Mirror; set => Set(() => _s.Destination = value ? OutputDestination.Mirror : OutputDestination.SameFolder); }
    public string? MirrorRoot { get => _s.MirrorRoot; set => Set(() => _s.MirrorRoot = Blank(value)); }
    public bool TrashOriginals { get => _s.TrashOriginals; set => Set(() => _s.TrashOriginals = value); }

    // ── Sistema ──
    public string? TempDir { get => _s.TempDir; set => Set(() => _s.TempDir = Blank(value)); }
    public decimal Threads { get => _s.Threads ?? 0; set => Set(() => _s.Threads = value > 0 ? (int)value : null); }
    public string? ToolsDir { get => _s.ToolsDir; set { Set(() => _s.ToolsDir = Blank(value)); RefreshTools(); } }
    public Choice<ProcessPriority>? Priority
    {
        get => Priorities.FirstOrDefault(c => c.Value == _s.Priority);
        set { if (value is not null) Set(() => _s.Priority = value.Value); }
    }

    // ── Automatización ──
    public bool ScheduleEnabled { get => _s.ScheduleEnabled; set => Set(() => _s.ScheduleEnabled = value); }
    public TimeSpan? ScheduleStart { get => Time(_s.ScheduleStart); set { if (value is { } v) Set(() => _s.ScheduleStart = Hhmm(v)); } }
    public TimeSpan? ScheduleEnd { get => Time(_s.ScheduleEnd); set { if (value is { } v) Set(() => _s.ScheduleEnd = Hhmm(v)); } }
    public bool WakeToStart { get => _s.WakeToStart; set => Set(() => _s.WakeToStart = value); }
    public bool IsWakeSupported => WakeTimer.IsSupported;
    public bool PauseWhenActive { get => _s.PauseWhenActive; set => Set(() => _s.PauseWhenActive = value); }
    public decimal IdleMinutes { get => _s.IdleMinutes; set => Set(() => _s.IdleMinutes = Math.Clamp((int)value, 1, 240)); }
    public bool IsIdleSupported { get; } = IdleTime.IsSupported;
    public string? NotifyUrl { get => _s.NotifyUrl; set => Set(() => _s.NotifyUrl = Blank(value)); }
    [ObservableProperty] private string _notifyStatus = "";

    [RelayCommand]
    private async Task TestNotifyAsync()
    {
        var l = Localizer.Instance;
        NotifyStatus = l["notify.sending"];
        var error = await Notifier.SendAsync(_s.NotifyUrl, l["notify.testTitle"], l["notify.testMessage"], "tada");
        NotifyStatus = error is null ? l["notify.sent"] : l.Translate($"notify.error|{error}");
    }

    public ObservableCollection<string> WatchedFolders { get; } = new();
    /// <summary>Lo conecta App: marca como vistos los vídeos que ya había en la carpeta.</summary>
    public Func<string, Task>? WatchedFolderAdded { get; set; }

    /// <summary>La carpeta solo se vigila cuando ya se han apuntado sus vídeos actuales: si no, el sondeo los encolaría todos.</summary>
    public async Task AddWatchedFolderAsync(string folder)
    {
        if (_s.WatchedFolders.Contains(folder)) return;
        if (WatchedFolderAdded is { } baseline) await baseline(folder);
        if (_s.WatchedFolders.Contains(folder)) return;
        Set(() => _s.WatchedFolders.Add(folder));
        WatchedFolders.Add(folder);
    }

    [RelayCommand]
    private void RemoveWatchedFolder(string folder)
    {
        Set(() => _s.WatchedFolders.Remove(folder));
        WatchedFolders.Remove(folder);
    }

    public ObservableCollection<FolderProfileRow> FolderProfiles { get; } = new();

    /// <summary>Guarda el perfil actual para una carpeta; si ya tenía uno, lo sustituye.</summary>
    public void AddFolderProfile(string folder)
    {
        Set(() =>
        {
            _s.FolderProfiles.RemoveAll(f => string.Equals(f.Folder, folder, StringComparison.OrdinalIgnoreCase));
            _s.FolderProfiles.Add(new FolderProfile(folder, _s.Profile));
        });
        RefreshFolderLists();
    }

    [RelayCommand]
    private void RemoveFolderProfile(FolderProfileRow row)
    {
        Set(() => _s.FolderProfiles.Remove(row.Profile));
        RefreshFolderLists();
    }

    private void RefreshFolderLists()
    {
        var l = Localizer.Instance;
        WatchedFolders.Clear();
        foreach (var f in _s.WatchedFolders) WatchedFolders.Add(f);
        FolderProfiles.Clear();
        foreach (var f in _s.FolderProfiles)
            FolderProfiles.Add(new FolderProfileRow(f, string.Format(CultureInfo.InvariantCulture, "{0} · {1} · VMAF {2} · P{3} · ≤{4} %",
                f.Folder, l[$"settings.mode{f.Profile.Mode}"], f.Profile.MinVmaf, f.Profile.Preset, f.Profile.MaxEncodedPercent)));
    }

    public bool MinimizeToTray { get => _s.MinimizeToTray; set => Set(() => _s.MinimizeToTray = value); }
    public bool CanHideToTray => !OperatingSystem.IsLinux();
    [ObservableProperty] private string _startupError = "";

    public bool StartWithSystem
    {
        get => _s.StartWithSystem;
        set
        {
            try
            {
                Autostart.Apply(value);
                StartupError = "";
                Set(() => _s.StartWithSystem = value);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                StartupError = e.Message;
                OnPropertyChanged();
            }
        }
    }

    private static TimeSpan? Time(string value) => TimeWindow.Parse(value)?.ToTimeSpan();
    private static string Hhmm(TimeSpan t) => TimeOnly.FromTimeSpan(t).ToString("HH:mm", CultureInfo.InvariantCulture);

    // ── Actualizaciones ──
    private UpdateService? _updates;

    /// <summary>Lo conecta App después de crear la cola (el servicio necesita saber si está en marcha).</summary>
    public void AttachUpdates(UpdateService updates)
    {
        _updates = updates;
        updates.Changed += () => Avalonia.Threading.Dispatcher.UIThread.Post(RefreshUpdates);
        RefreshUpdates();
    }

    public bool CheckUpdates
    {
        get => _s.CheckUpdates;
        set => Set(() => _s.CheckUpdates = value);
    }

    [ObservableProperty] private string _updateVersionText = "";
    [ObservableProperty] private string _updateStatusText = "";
    [ObservableProperty] private bool _canUpdate;
    [ObservableProperty] private string _updateButtonText = "";

    [RelayCommand]
    private Task CheckUpdatesNowAsync() => _updates?.CheckAsync(manual: true) ?? Task.CompletedTask;

    [RelayCommand]
    private Task UpdateNowAsync() => _updates?.RequestUpdateAsync() ?? Task.CompletedTask;

    public void RefreshUpdates()
    {
        if (_updates is not { } u) return;
        var l = Localizer.Instance;
        UpdateVersionText = l.Translate($"update.current|{u.Current.ToString(3)}");
        var latest = u.Latest;
        CanUpdate = latest is { Available: true } && !u.IsBusy && !u.ReadyToInstall;
        UpdateButtonText = latest?.Asset is null ? l["update.openPage"] : l.Translate($"update.install|{latest.Tag}");
        UpdateStatusText = u.IsBusy && latest is { Available: true } ? l.Translate($"update.downloading|{(int)(u.Progress * 100)}")
            : u.IsBusy ? l["update.checking"]
            : u.Error is { } error ? l.Translate(error)
            : u.ReadyToInstall ? l.Translate($"update.waitingQueue|{latest!.Tag}")
            : latest is { Available: true } ? l.Translate($"update.available|{latest.Tag}")
            : latest is not null ? l["update.upToDate"]
            : "";
    }

    // ── Apariencia ──
    public Choice<string>? Language
    {
        get => Languages.FirstOrDefault(c => c.Value == _s.Language);
        set
        {
            if (value is null || value.Value == _s.Language) return;
            Set(() => _s.Language = value.Value);
            Localizer.Instance.SetLanguage(value.Value);
        }
    }

    [RelayCommand]
    private void SelectTheme(string key)
    {
        if (key == _s.Theme || !VineThemes.IsKnown(key)) return;
        Set(() => _s.Theme = key);
        _applyLook();
        // En sitio y no reconstruyendo: la muestra con el foco sigue en el árbol visual.
        foreach (var swatch in ThemeGroups.SelectMany(g => g.Themes)) swatch.IsSelected = swatch.Key == key;
    }

    public Choice<string>? SelectedThematicStyle
    {
        get => ThematicStyles.FirstOrDefault(c => c.Value == _s.ThematicStyle);
        set { if (value is not null && value.Value != _s.ThematicStyle) { Set(() => _s.ThematicStyle = value.Value); _applyLook(); } }
    }

    public Choice<string>? SelectedThematicFont
    {
        get => ThematicFonts.FirstOrDefault(c => c.Value == _s.ThematicFont);
        set { if (value is not null && value.Value != _s.ThematicFont) { Set(() => _s.ThematicFont = value.Value); _applyLook(); } }
    }

    public Choice<string>? ThemeMode
    {
        get => ThemeModes.FirstOrDefault(m => m.Value == _s.ThemeMode);
        set { if (value is not null && value.Value != _s.ThemeMode) { Set(() => _s.ThemeMode = value.Value); _applyLook(); } }
    }

    public bool IsTimeMode => _s.ThemeMode == "time";
    public TimeSpan? DayStart { get => Time(_s.DayStart); set { if (value is { } v) { Set(() => _s.DayStart = Hhmm(v)); _applyLook(); } } }
    public TimeSpan? NightStart { get => Time(_s.NightStart); set { if (value is { } v) { Set(() => _s.NightStart = Hhmm(v)); _applyLook(); } } }
    public bool FadeThemes { get => _s.FadeThemes; set => Set(() => _s.FadeThemes = value); }

    public void RefreshTools()
    {
        ToolVersions = string.Join('\n', Enum.GetValues<Tool>().Select(t =>
            BinaryLocator.Find(t, _s.ToolsDir) is { } path
                ? $"{BinaryLocator.FileName(t)}: {BinaryLocator.Version(path) ?? "?"} — {path}"
                : $"{BinaryLocator.FileName(t)}: {Localizer.Instance["settings.toolMissing"]}"));
    }

    private void RefreshTexts()
    {
        var l = Localizer.Instance;
        BuildThemeGroups();
        ThematicStyles = [new("subtle", l["settings.styleSubtle"]), new("expressive", l["settings.styleExpressive"])];
        ThematicFonts = [new("none", l["settings.fontNone"]), new("minimal", l["settings.fontMinimal"]), new("full", l["settings.fontFull"])];
        ThemeModes = [new("native", l["settings.modeNative"]), new("light", l["settings.modeLight"]), new("dark", l["settings.modeDark"]),
            new("time", l["settings.modeTime"])];
        Priorities = [new(ProcessPriority.Normal, l["settings.priorityNormal"]), new(ProcessPriority.BelowNormal, l["settings.priorityBelow"]),
            new(ProcessPriority.Idle, l["settings.priorityIdle"])];
        FloorActions = [new(FloorExhaustedAction.Skip, l["settings.floorSkip"]), new(FloorExhaustedAction.UseBest, l["settings.floorUseBest"])];
        OnPropertyChanged(nameof(SelectedThematicStyle));
        OnPropertyChanged(nameof(SelectedThematicFont));
        OnPropertyChanged(nameof(ThemeMode));
        OnPropertyChanged(nameof(Priority));
        OnPropertyChanged(nameof(FloorAction));
        RefreshUpdates();
        RefreshGpu();
        RefreshFolderLists();
    }

    /// <summary>Grupos en el orden del catálogo; "Sistema" abre el grupo Base con los colores de claro y oscuro.</summary>
    private void BuildThemeGroups()
    {
        var l = Localizer.Instance;
        static IBrush B(string hex) => new ImmutableSolidColorBrush(VineThemes.ParseColor(hex));
        ThemeSwatch Swatch(VineTheme t) => new(t.Key, l[$"theme.{t.Key}"], t.Icon, B(t.Background), B(t.CardBackground), B(t.Primary), t.Key == _s.Theme);
        var light = VineThemes.Get("light");
        var dark = VineThemes.Get("dark");
        var system = new ThemeSwatch(VineThemes.SystemKey, l["theme.system"], "🖥️", B(light.Background), B(dark.CardBackground), B(dark.Primary),
            _s.Theme == VineThemes.SystemKey);
        ThemeGroups = VineThemes.All.GroupBy(t => t.Group)
            .Select(g => new ThemeGroup(l[$"themeGroup.{g.Key}"],
                g.Key == "Base" ? [system, .. g.Select(Swatch)] : g.Select(Swatch).ToList()))
            .ToList();
    }

    private void SetProfile(EncodeProfile profile) => Set(() => _s.Profile = profile);

    private void Set(Action change)
    {
        change();
        _save();
        OnPropertyChanged(string.Empty);
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
