using AbAv1Gui.Desktop.Services;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AbAv1Gui.Desktop.ViewModels;

/// <summary>Elemento del riel de navegación (misma estructura que NavItemViewModel de Vine Orb).</summary>
public sealed partial class NavItem(int index, string titleKey, Geometry geometry, Action<int> navigate) : ObservableObject
{
    public int Index { get; } = index;
    public Geometry Geometry { get; } = geometry;
    public string Title => Localizer.Instance[titleKey];
    [ObservableProperty] private bool _isActive;

    [RelayCommand]
    private void Navigate() => navigate(Index);

    public void RefreshTitle() => OnPropertyChanged(nameof(Title));
}

public sealed partial class ShellViewModel : ObservableObject
{
    // Iconos de trazo en una caja de 24×24: lista con reproducción y engranaje.
    private static readonly Geometry QueueIcon = Geometry.Parse("M4,6 H14 M4,12 H14 M4,18 H11 M16,14 L21,17 L16,20 Z");
    private static readonly Geometry SettingsIcon = Geometry.Parse(
        "M15.5,12 A3.5,3.5 0 1 1 8.5,12 A3.5,3.5 0 1 1 15.5,12 Z M12,2 V5 M12,19 V22 M2,12 H5 M19,12 H22 M4.9,4.9 L7,7 M17,17 L19.1,19.1 M4.9,19.1 L7,17 M17,7 L19.1,4.9");

    private static readonly Geometry HistoryIcon = Geometry.Parse("M5,20 V11 M12,20 V5 M19,20 V14 M3,20 H21");

    public ShellViewModel(QueueViewModel queue, SettingsViewModel settings, HistoryViewModel history)
    {
        Queue = queue;
        Settings = settings;
        History = history;
        NavItems = [new NavItem(0, "nav.queue", QueueIcon, i => PageIndex = i), new NavItem(1, "nav.history", HistoryIcon, i => PageIndex = i),
            new NavItem(2, "nav.settings", SettingsIcon, i => PageIndex = i)];
        NavItems[0].IsActive = true;
        Localizer.Instance.LanguageChanged += () =>
        {
            foreach (var item in NavItems) item.RefreshTitle();
            OnPropertyChanged(nameof(PageTitle));
        };
    }

    public QueueViewModel Queue { get; }
    public SettingsViewModel Settings { get; }
    public HistoryViewModel History { get; }
    public IReadOnlyList<NavItem> NavItems { get; }

    [ObservableProperty] private int _pageIndex;
    [ObservableProperty] private string? _notice;

    public object CurrentPage => PageIndex switch { 0 => Queue, 1 => History, _ => Settings };
    public string PageTitle => NavItems[PageIndex].Title;

    /// <summary>Se cambió de página: la ventana reproduce la escena de transición de los temáticos.</summary>
    public event Action? PageChanged;

    partial void OnPageIndexChanged(int value)
    {
        foreach (var item in NavItems) item.IsActive = item.Index == value;
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(PageTitle));
        if (value == 2) Settings.RefreshTools();
        PageChanged?.Invoke();
    }
}
