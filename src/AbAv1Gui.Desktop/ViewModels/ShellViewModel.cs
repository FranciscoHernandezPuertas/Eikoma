using CommunityToolkit.Mvvm.ComponentModel;

namespace AbAv1Gui.Desktop.ViewModels;

public sealed partial class ShellViewModel(QueueViewModel queue, SettingsViewModel settings) : ObservableObject
{
    public QueueViewModel Queue { get; } = queue;
    public SettingsViewModel Settings { get; } = settings;

    [ObservableProperty] private int _pageIndex;
    [ObservableProperty] private string? _notice;

    public object CurrentPage => PageIndex == 0 ? Queue : Settings;

    partial void OnPageIndexChanged(int value)
    {
        OnPropertyChanged(nameof(CurrentPage));
        if (value == 1) Settings.RefreshTools();
    }
}
