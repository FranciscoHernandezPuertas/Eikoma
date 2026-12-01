using AbAv1Gui.Desktop.ViewModels;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace AbAv1Gui.Desktop.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    private SettingsViewModel? Vm => DataContext as SettingsViewModel;

    private async void OnAddWatched(object? sender, RoutedEventArgs e)
    {
        foreach (var folder in await PickFoldersAsync())
            if (Vm is { } vm) await vm.AddWatchedFolderAsync(folder);
    }

    private async void OnAddProfile(object? sender, RoutedEventArgs e)
    {
        foreach (var folder in await PickFoldersAsync()) Vm?.AddFolderProfile(folder);
    }

    private async Task<IEnumerable<string>> PickFoldersAsync()
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage) return [];
        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = true });
        return folders.Select(f => f.TryGetLocalPath()).OfType<string>().ToList();
    }
}
