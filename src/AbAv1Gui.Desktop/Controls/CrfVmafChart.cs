using System.Collections.Specialized;
using System.Globalization;
using AbAv1Gui.Desktop.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AbAv1Gui.Desktop.Controls;

/// <summary>Muestras de la búsqueda: CRF (5–55) en X, VMAF (70–100) en Y, con la línea del objetivo.</summary>
public sealed class CrfVmafChart : Control
{
    private const double VmafMin = 70, VmafMax = 100;

    public static readonly StyledProperty<IEnumerable<ChartPoint>?> PointsProperty =
        AvaloniaProperty.Register<CrfVmafChart, IEnumerable<ChartPoint>?>(nameof(Points));

    public static readonly StyledProperty<double> TargetProperty =
        AvaloniaProperty.Register<CrfVmafChart, double>(nameof(Target), 95);

    public static readonly StyledProperty<string> AxisLabelProperty =
        AvaloniaProperty.Register<CrfVmafChart, string>(nameof(AxisLabel), "CRF");

    static CrfVmafChart() => AffectsRender<CrfVmafChart>(PointsProperty, TargetProperty, AxisLabelProperty);

    public string AxisLabel { get => GetValue(AxisLabelProperty); set => SetValue(AxisLabelProperty, value); }

    public IEnumerable<ChartPoint>? Points { get => GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
    public double Target { get => GetValue(TargetProperty); set => SetValue(TargetProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PointsProperty) return;
        if (change.OldValue is INotifyCollectionChanged old) old.CollectionChanged -= OnPointsChanged;
        if (change.NewValue is INotifyCollectionChanged now) now.CollectionChanged += OnPointsChanged;
    }

    private void OnPointsChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w < 40 || h < 30) return;
        var primary = Brush("VinePrimaryBrush", Brushes.DodgerBlue);
        var border = Brush("VineBorderBrush", Brushes.Gray);
        var text = Brush("VineTextBrush", Brushes.White);
        const double left = 30, bottom = 18;
        // Eje X según los puntos: CRF de SVT (≈5–55) y QP de hardware (0–51 o 0–255) caben igual.
        var xs = (Points ?? []).Select(p => p.Crf).ToList();
        var CrfMin = xs.Count > 0 ? xs.Min() - 5 : 5;
        var CrfMax = xs.Count > 0 ? Math.Max(xs.Max() + 5, CrfMin + 10) : 55;
        double X(double crf) => left + (Math.Clamp(crf, CrfMin, CrfMax) - CrfMin) / (CrfMax - CrfMin) * (w - left - 4);
        double Y(double vmaf) => (1 - (Math.Clamp(vmaf, VmafMin, VmafMax) - VmafMin) / (VmafMax - VmafMin)) * (h - bottom - 4) + 4;

        var axis = new Pen(border, 1);
        ctx.DrawLine(axis, new Point(left, Y(VmafMin)), new Point(w - 4, Y(VmafMin)));
        ctx.DrawLine(axis, new Point(left, Y(VmafMax)), new Point(left, Y(VmafMin)));
        ctx.DrawLine(new Pen(border, 1, new DashStyle([4, 4], 0)), new Point(left, Y(Target)), new Point(w - 4, Y(Target)));
        Label(ctx, text, Target.ToString("0.#", CultureInfo.InvariantCulture), 2, Y(Target) - 7);
        Label(ctx, text, AxisLabel, w - 30, h - bottom + 2);
        Label(ctx, text, "70", 6, Y(VmafMin) - 7);

        foreach (var p in Points ?? [])
            ctx.DrawEllipse(primary, null, new Point(X(p.Crf), Y(p.Vmaf)), 4, 4);
    }

    private static void Label(DrawingContext ctx, IBrush brush, string value, double x, double y) =>
        ctx.DrawText(new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Typeface.Default, 10, brush),
            new Point(x, y));

    private IBrush Brush(string key, IBrush fallback) =>
        this.TryFindResource(key, out var value) && value is IBrush brush ? brush : fallback;
}
