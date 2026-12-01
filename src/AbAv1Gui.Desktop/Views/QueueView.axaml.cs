using System.Diagnostics;
using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace AbAv1Gui.Desktop.Views;

public partial class QueueView : UserControl
{
    public QueueView()
    {
        InitializeComponent();
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private QueueViewModel? Vm => DataContext as QueueViewModel;

    private async void OnAddFiles(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage) return;
        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = true,
            FileTypeFilter = [new FilePickerFileType("Video") { Patterns = ["*.mp4", "*.mkv", "*.avi", "*.mov", "*.webm"] }],
        });
        Vm?.AddFiles(files.Select(f => f.TryGetLocalPath()).OfType<string>());
    }

    private async void OnAddFolder(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this)?.StorageProvider is not { } storage) return;
        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = true });
        foreach (var path in folders.Select(f => f.TryGetLocalPath()).OfType<string>()) Vm?.AddFolder(path);
    }

    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.TryGetFiles() is { } items)
            Vm?.AddFiles(items.Select(i => i.TryGetLocalPath()).OfType<string>());
    }

    private void OnCompare(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not QueueRowViewModel { Item.OutputPath: { } output } row || Vm is not { } vm) return;
        var settings = vm.Settings;
        new CompareWindow(row.Item.SourcePath, output, () => settings).Show((Window)TopLevel.GetTopLevel(this)!);
    }

    private void OnOpenLog(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not QueueRowViewModel row) return;
        var log = App.LogPath(row.Item);
        if (File.Exists(log)) Process.Start(new ProcessStartInfo(log) { UseShellExecute = true });
    }
}
