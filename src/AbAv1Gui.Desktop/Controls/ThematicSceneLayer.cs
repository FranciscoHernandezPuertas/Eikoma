// Copia de VineOrb.Desktop/Controls/ThematicSceneLayer.cs (Vine Orb).
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using AbAv1Gui.Desktop.Themes;

namespace AbAv1Gui.Desktop.Controls;

/// <summary>
/// Capa de un solo uso que pinta la escena de transición del tema Temático al cambiar de página
/// (paridad con playThematicScene de js/thematicTransitions.js). Las formas las calcula
/// <see cref="ThematicScenes.Frame"/>; aquí solo se pintan, un fotograma por frame de composición.
/// Nunca recibe eventos y se oculta al terminar.
/// </summary>
public sealed class ThematicSceneLayer : Control
{
    private readonly Stopwatch _clock = new();
    private SceneSpec? _scene;
    private Func<string, Color> _color = _ => Colors.Gray;
    private double _t;

    public ThematicSceneLayer()
    {
        IsHitTestVisible = false;
        IsVisible = false;
        ClipToBounds = true;
    }

    /// <summary>Reproduce la escena (una nueva sustituye a la que esté en curso).</summary>
    public void Play(SceneSpec scene, Func<string, Color> color)
    {
        _scene = scene;
        _color = color;
        _t = 0;
        _clock.Restart();
        IsVisible = true;
        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(OnFrame);
    }

    public void Stop()
    {
        _scene = null;
        _clock.Reset();
        IsVisible = false;
    }

    private void OnFrame(TimeSpan _)
    {
        if (_scene is not { } scene) return;
        _t = Math.Min(1, _clock.Elapsed.TotalMilliseconds / scene.Ms);
        InvalidateVisual();
        if (_t >= 1) Stop();
        else TopLevel.GetTopLevel(this)?.RequestAnimationFrame(OnFrame);
    }

    public override void Render(DrawingContext context)
    {
        if (_scene is not { } scene || Bounds.Width < 1 || Bounds.Height < 1) return;
        foreach (var p in ThematicScenes.Frame(scene, _t, Bounds.Width, Bounds.Height))
        {
            var brush = new ImmutableSolidColorBrush(_color(p.Color), p.Alpha);
            using var _ = context.PushTransform(Matrix.CreateRotation(p.Rot * Math.PI / 180) * Matrix.CreateTranslation(p.X, p.Y));
            double w = p.W, h = p.H;
            var box = new Rect(-w / 2, -h / 2, w, h);
            switch (p.Shape)
            {
                case "ellipse": context.DrawEllipse(brush, null, default, w / 2, h / 2); break;
                case "ring": context.DrawEllipse(null, new ImmutablePen(brush, p.Sw), default, w / 2, h / 2); break;
                case "frame": context.DrawRectangle(null, new ImmutablePen(brush, p.Sw), box); break;
                case "diamond": context.DrawGeometry(brush, null, Polygon((0, -h / 2), (w / 2, 0), (0, h / 2), (-w / 2, 0))); break;
                case "tri": context.DrawGeometry(brush, null, Polygon((0, -h / 2), (w / 2, h / 2), (-w / 2, h / 2))); break;
                case "para":
                {
                    var s = h * 0.35;
                    context.DrawGeometry(brush, null, Polygon((-w / 2 + s, -h / 2), (w / 2 + s, -h / 2), (w / 2 - s, h / 2), (-w / 2 - s, h / 2)));
                    break;
                }
                case "star":
                    context.DrawGeometry(brush, null, Polygon((0, -h / 2), (w * 0.12, -h * 0.12), (w / 2, 0), (w * 0.12, h * 0.12),
                        (0, h / 2), (-w * 0.12, h * 0.12), (-w / 2, 0), (-w * 0.12, -h * 0.12)));
                    break;
                default: context.DrawRectangle(brush, null, box); break;
            }
        }
    }

    private static StreamGeometry Polygon(params (double X, double Y)[] points)
    {
        var geometry = new StreamGeometry();
        using var g = geometry.Open();
        g.BeginFigure(new Point(points[0].X, points[0].Y), true);
        for (var i = 1; i < points.Length; i++) g.LineTo(new Point(points[i].X, points[i].Y));
        g.EndFigure(true);
        return geometry;
    }
}
