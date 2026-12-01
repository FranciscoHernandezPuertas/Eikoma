using AbAv1Gui.Desktop.Controls;
using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.Themes;
using AbAv1Gui.Desktop.ViewModels;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using SukiUI.Controls;

namespace AbAv1Gui.Desktop.Views;

public partial class MainWindow : SukiWindow
{
    private bool _closeConfirmed;

    /// <summary>El usuario eligió cerrar con la cola en marcha: la cola se para para salir, no para actualizar.</summary>
    public bool IsClosing { get; private set; }

    public MainWindow() => InitializeComponent();

    private ShellViewModel? Vm => DataContext as ShellViewModel;
    private ShellViewModel? _subscribed;

    // Los seis primeros temáticos no tienen gramática --tx: chispa y cálido salen de la variante del acento.
    private static readonly HashSet<string> NoTxThemes =
        [VineThemes.PhantomKey, VineThemes.BlueHourKey, VineThemes.SignalMistKey, VineThemes.AstralAtlasKey, VineThemes.WildsKey, VineThemes.SkywardKey];

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_subscribed is not null) _subscribed.PageChanged -= PlayScene;
        _subscribed = Vm;
        if (_subscribed is not null) _subscribed.PageChanged += PlayScene;
    }

    /// <summary>
    /// Escena de transición del tema (port de MainWindow.PlayScene de Vine Orb). ThemeDecor solo publica la clave
    /// en Expresivo y fuera de OLED; aquí se descarta además el alto contraste.
    /// </summary>
    private void PlayScene()
    {
        if (Classes.Contains("high-contrast") || !(this.TryFindResource("VineThematicSceneKey", out var k) && k is string key)
            || ThematicScenes.For(key) is not { } scene || this.FindControl<ThematicSceneLayer>("ThematicScene") is not { } layer) return;
        Color Res(string name, Color fallback) => this.TryFindResource(name, out var v) && v is ISolidColorBrush b ? b.Color : fallback;
        var accent = Res("VinePrimaryBrush", Colors.Gray);
        var variant = Res("VinePrimaryVariantBrush", accent);
        var tx = !NoTxThemes.Contains(key);
        var palette = new Dictionary<string, Color>
        {
            ["accent"] = accent,
            ["spark"] = tx ? Res("VineTxSparkBrush", variant) : variant,
            ["warm"] = tx ? Res("VineTxWarmBrush", variant) : variant,
            ["text"] = Res("VineTextBrush", Colors.White),
            ["bg"] = Res("VineBackgroundBrush", Colors.Black),
            ["card"] = Res("VineCardBrush", Colors.Black),
        };
        layer.Play(scene, role => palette.TryGetValue(role, out var c) ? c : Color.TryParse(role, out var hex) ? hex : accent);
    }

    /// <summary>
    /// Cambia el tema con un fundido: el contenido reaparece en 350 ms sobre el fondo del tema nuevo.
    /// shortcut: no es un fundido cruzado (la foto con RenderTargetBitmap sale mal escalada con DPI distinto de 100 %).
    /// </summary>
    public void FadeThemeChange(Action apply)
    {
        if (this.FindControl<Panel>("Root") is not { } root)
        {
            apply();
            return;
        }
        root.Transitions = null;
        root.Opacity = 0.25;
        apply();
        root.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(350), Easing = new CubicEaseOut() }];
        Dispatcher.UIThread.Post(() => root.Opacity = 1, DispatcherPriority.Render);
    }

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
        IsClosing = true;

        // En pausa por el horario el archivo no avanza: "terminar este" esperaría horas. Se detiene (vuelve a Pendiente).
        if (choice == 0 && !vm.Queue.PausedByAutomation) vm.Queue.PauseAfterCurrentCommand.Execute(null);
        else vm.Queue.Stop();
        // Se espera a que el runner termine: así la cola queda guardada y sin temporales.
        while (vm.Queue.IsRunning) await Task.Delay(200);
        _closeConfirmed = true;
        Close();
    }
}
