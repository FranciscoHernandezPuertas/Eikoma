using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media.Transformation;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace AbAv1Gui.Setup;

public sealed partial class MainWindow : Window
{
    private readonly SetupViewModel? _vm;
    private bool _closing;

    public MainWindow() => InitializeComponent();

    public MainWindow(SetupViewModel vm) : this()
    {
        _vm = vm;
        DataContext = vm;
        vm.PickFolder = PickFolderAsync;
        vm.CloseRequested += () => Dispatcher.UIThread.Post(() => { _closing = true; Close(); });
        vm.PropertyChanged += OnViewModelChanged;
        Opened += async (_, _) => await vm.StartAsync();
        Closing += (_, e) => { if (!_closing && !vm.TryClose()) e.Cancel = true; };
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SetupViewModel.Page)) return;
        Pages.Opacity = 0;
        Pages.RenderTransform = TransformOperations.Parse("translateY(8px)");
        Dispatcher.UIThread.Post(() =>
        {
            Pages.Opacity = 1;
            Pages.RenderTransform = TransformOperations.Parse("translateY(0px)");
        }, DispatcherPriority.Render);
    }

    private async Task<string?> PickFolderAsync()
    {
        var picked = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = _vm?.T["optionsBrowseTitle"],
        });
        return picked.FirstOrDefault()?.TryGetLocalPath();
    }
}
