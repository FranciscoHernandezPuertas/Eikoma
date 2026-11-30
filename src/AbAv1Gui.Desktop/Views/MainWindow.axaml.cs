using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.ViewModels;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SukiUI.Controls;

namespace AbAv1Gui.Desktop.Views;

public partial class MainWindow : SukiWindow
{
    private bool _closeConfirmed;

    public MainWindow() => InitializeComponent();

    private ShellViewModel? Vm => DataContext as ShellViewModel;

    private void OnDismissNotice(object? sender, RoutedEventArgs e)
    {
        if (Vm is not null) Vm.Notice = null;
    }

    /// <summary>Cerrar con la cola en marcha: terminar el archivo, detener ya o cancelar.</summary>
    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        if (_closeConfirmed || Vm is not { Queue.IsRunning: true } vm) return;
        e.Cancel = true;
        var l = Localizer.Instance;
        var choice = await Dialogs.ChoiceAsync(this, l["dialog.closeTitle"], l["dialog.closeMessage"],
            l["dialog.closeAfterCurrent"], l["dialog.closeNow"], l["dialog.cancel"]);
        if (choice is < 0 or 2) return;

        if (choice == 0) vm.Queue.PauseAfterCurrentCommand.Execute(null);
        else vm.Queue.Stop();
        // Se espera a que el runner termine: así la cola queda guardada y sin temporales.
        while (vm.Queue.IsRunning) await Task.Delay(200);
        _closeConfirmed = true;
        Close();
    }
}
