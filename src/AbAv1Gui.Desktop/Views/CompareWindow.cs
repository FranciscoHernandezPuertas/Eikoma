using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Core.Verify;
using AbAv1Gui.Desktop.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using SukiUI.Controls;

namespace AbAv1Gui.Desktop.Views;

/// <summary>
/// Comparador: el mismo fotograma del original (izquierda) y del convertido (derecha), con un separador que se arrastra.
/// shortcut: sin mapeo de tonos, un HDR se ve apagado en los dos lados por igual; añadir zscale/tonemap si se pide.
/// </summary>
public sealed class CompareWindow : SukiWindow
{
    private readonly string _source;
    private readonly string _output;
    private readonly ProcessToolRunner _tools;
    private readonly string _tempDir = Directory.CreateTempSubdirectory("eikoma-compare-").FullName;
    private readonly Image _left = new() { Stretch = Stretch.Uniform };
    private readonly Image _right = new() { Stretch = Stretch.Uniform };
    private readonly Slider _split = new() { Minimum = 0, Maximum = 1, Value = 0.5 };
    private readonly Slider _position = new() { Minimum = 0, Maximum = 1, Value = 0.3 };
    private readonly TextBlock _status = new() { Opacity = 0.7, TextWrapping = TextWrapping.Wrap };
    private TimeSpan _duration;
    private CancellationTokenSource? _load;

    public CompareWindow(string source, string output, Func<AppSettings> settings)
    {
        _source = source;
        _output = output;
        _tools = new ProcessToolRunner(settings); // propio: una pausa de la cola no debe congelar el comparador
        var l = Localizer.Instance;
        Title = $"{l["compare.title"]} · {Path.GetFileName(source)}";
        Width = 1100;
        Height = 760;

        var labels = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        labels.Children.Add(new TextBlock { Text = l["compare.original"], FontWeight = FontWeight.SemiBold });
        var right = new TextBlock { Text = l["compare.converted"], FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Right };
        Grid.SetColumn(right, 1);
        labels.Children.Add(right);

        SetName(_split, l["compare.split"]);
        SetName(_position, l["compare.position"]);
        var layout = new DockPanel { Margin = new Thickness(16) };
        var bottom = new StackPanel { Spacing = 6, Margin = new Thickness(0, 10, 0, 0) };
        bottom.Children.Add(new TextBlock { Text = l["compare.split"] });
        bottom.Children.Add(_split);
        bottom.Children.Add(new TextBlock { Text = l["compare.position"] });
        bottom.Children.Add(_position);
        bottom.Children.Add(_status);
        DockPanel.SetDock(labels, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        layout.Children.Add(labels);
        layout.Children.Add(bottom);
        layout.Children.Add(new Panel { Children = { _left, _right } });
        Content = layout;

        _split.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) UpdateClip(); };
        _right.PropertyChanged += (_, e) => { if (e.Property == BoundsProperty) UpdateClip(); };
        _position.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) _ = LoadAsync(debounce: true); };
        Opened += async (_, _) => await LoadAsync(debounce: false);
        Closed += (_, _) =>
        {
            _load?.Cancel();
            try { Directory.Delete(_tempDir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        };
    }

    private static void SetName(Control c, string name) => Avalonia.Automation.AutomationProperties.SetName(c, name);

    /// <summary>El convertido solo se ve a la derecha del separador.</summary>
    private void UpdateClip()
    {
        var b = _right.Bounds;
        _right.Clip = new RectangleGeometry(new Rect(b.Width * _split.Value, 0, b.Width * (1 - _split.Value), b.Height));
    }

    private async Task LoadAsync(bool debounce)
    {
        _load?.Cancel();
        var cts = _load = new CancellationTokenSource();
        try
        {
            if (debounce) await Task.Delay(300, cts.Token);
            _status.Text = Localizer.Instance["compare.loading"];
            if (_duration == TimeSpan.Zero)
            {
                var probe = await _tools.RunAsync(Tool.Ffprobe, CommandBuilder.Probe(_output), null, null, cts.Token);
                _duration = MediaVerifier.Parse(string.Join('\n', probe.Stdout)).Duration;
            }
            var seconds = _duration.TotalSeconds * _position.Value;
            var left = await FrameAsync(_source, seconds, "a", cts.Token);
            var right = await FrameAsync(_output, seconds, "b", cts.Token);
            Swap(_left, left);
            Swap(_right, right);
            UpdateClip();
            _status.Text = $"{TimeSpan.FromSeconds(seconds):hh\\:mm\\:ss} · {SizeOf(_source)} → {SizeOf(_output)}";
        }
        catch (OperationCanceledException)
        {
            // Otro fotograma pedido entretanto, o ventana cerrada.
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or System.Text.Json.JsonException or ArgumentException)
        {
            _status.Text = Localizer.Instance.Translate($"compare.error|{e.Message}");
        }
    }

    private static string SizeOf(string path) => ViewModels.QueueRowViewModel.Bytes(new FileInfo(path).Length);

    private static void Swap(Image image, Bitmap bitmap)
    {
        var old = image.Source as IDisposable;
        image.Source = bitmap;
        old?.Dispose();
    }

    private async Task<Bitmap> FrameAsync(string input, double seconds, string tag, CancellationToken ct)
    {
        if (!File.Exists(input)) throw new IOException(Localizer.Instance.Translate($"compare.missing|{input}"));
        var png = Path.Combine(_tempDir, $"{tag}-{Guid.NewGuid():N}.png");
        var r = await _tools.RunAsync(Tool.Ffmpeg, CommandBuilder.Frame(input, seconds, png), null, null, ct);
        if (r.ExitCode != 0 || !File.Exists(png)) throw new InvalidOperationException(r.StderrTail.LastOrDefault() ?? $"ffmpeg {r.ExitCode}");
        await using var stream = File.OpenRead(png);
        var bitmap = new Bitmap(stream);
        stream.Close();
        File.Delete(png);
        return bitmap;
    }
}
