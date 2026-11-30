

namespace AbAv1Gui.Desktop.Themes;

/// <summary>Una forma de la escena en un instante: centro, tamaño y giro (grados) en píxeles de la ventana.</summary>
public readonly record struct ScenePiece(string Shape, string Color, double Alpha, double X, double Y, double W, double H, double Rot, double Sw);

/// <summary>
/// Escenas de transición de los Temáticos: puerto literal de sceneFrame() de js/thematicTransitions.js
/// (los datos llegan generados en <see cref="ThematicScenesData"/>). Puro y determinista: la vista solo pinta.
/// </summary>
public static class ThematicScenes
{
    public static SceneSpec? For(string? themeKey) =>
        themeKey is not null && ThematicScenesData.All.TryGetValue(themeKey, out var scene) ? scene : null;

    /// <summary>Hash entero en [0, 1): mismos bits que sceneHash() de la web.</summary>
    public static double Hash(int i, int salt)
    {
        unchecked
        {
            var x = (uint)(i * 374761393 + salt * 668265263);
            x = (x ^ (x >> 13)) * 1274126177u;
            x ^= x >> 16;
            return x / 4294967296.0;
        }
    }

    public static double Ease(string name, double v) => name switch
    {
        "in" => v * v * v,
        "out" => 1 - Math.Pow(1 - v, 3),
        "io" => v < 0.5 ? 4 * v * v * v : 1 - Math.Pow(-2 * v + 2, 3) / 2,
        "back" => 1 + 2.70158 * Math.Pow(v - 1, 3) + 1.70158 * Math.Pow(v - 1, 2),
        "step" => Math.Min(1, Math.Floor(v * 4) / 4),
        "expo" => v >= 1 ? 1 : 1 - Math.Pow(2, -10 * v),
        _ => v,
    };

    private static double Clamp01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

    private static double[] Sample(double[][] k, double u, string ease)
    {
        if (u <= k[0][0]) return k[0];
        for (var j = 0; j < k.Length - 1; j++)
        {
            var (a, b) = (k[j], k[j + 1]);
            if (u > b[0]) continue;
            var v = Ease(ease, b[0] > a[0] ? (u - a[0]) / (b[0] - a[0]) : 1);
            var r = new double[a.Length];
            for (var i = 0; i < a.Length; i++) r[i] = a[i] + (b[i] - a[i]) * v;
            return r;
        }
        return k[^1];
    }

    private readonly record struct Slot(double X, double Y, double W, double H, double Rot, double D);

    private static List<Slot> Layout(SceneLayer l, double fw, double fh, double m, int seed)
    {
        var (s0, s1) = (l.Size[0], l.Size[1]);
        var n = l.N;
        var o = new List<Slot>();
        switch (l.Layout)
        {
            case "rows":
                for (var i = 0; i < n; i++) o.Add(new(fw / 2, (i + 0.5) * fh / n, s0 * fw, s1 * fh / n, 0, i));
                break;
            case "cols":
                for (var i = 0; i < n; i++) o.Add(new((i + 0.5) * fw / n, fh / 2, s0 * fw / n, s1 * fh, 0, i));
                break;
            case "grid":
            {
                var side = Math.Max(fw, fh) / n;
                int cols = (int)Math.Ceiling(fw / side), rows = (int)Math.Ceiling(fh / side);
                for (var r = 0; r < rows; r++)
                    for (var c = 0; c < cols; c++) o.Add(new((c + 0.5) * side, (r + 0.5) * side, s0 * side, s1 * side, 0, c + r));
                break;
            }
            case "scatter":
                for (var i = 0; i < n; i++) o.Add(new(Hash(i, seed + 5) * fw, Hash(i, seed + 6) * fh, s0 * m, s1 * m, 0, i));
                break;
            case "ring":
            {
                var radius = l.R * m;
                for (var i = 0; i < n; i++)
                {
                    var deg = i * 360.0 / n;
                    var rad = deg * Math.PI / 180;
                    o.Add(new(fw / 2 + radius * Math.Cos(rad), fh / 2 + radius * Math.Sin(rad), s0 * m, s1 * m, deg, i));
                }
                break;
            }
            case "center":
                for (var i = 0; i < n; i++)
                {
                    var f = (i + 1.0) / n;
                    o.Add(new(fw / 2, fh / 2, s0 * m * f, s1 * m * f, 0, i));
                }
                break;
            case "pts":
                for (var i = 0; i < l.Pts.Length; i++) o.Add(new(l.Pts[i][0] * fw, l.Pts[i][1] * fh, s0 * fw, s1 * fh, 0, i));
                break;
            default:
                o.Add(new(fw / 2, fh / 2, s0 * fw, s1 * fh, 0, 0));
                break;
        }
        return o;
    }

    private static double Rank(string order, Slot p, int i, int count, double fw, double fh, int seed) => order switch
    {
        "rev" => count - 1 - i,
        "mid" => Math.Abs(i - (count - 1) / 2.0),
        "edge" => (count - 1) / 2.0 - Math.Abs(i - (count - 1) / 2.0),
        "rand" => Hash(i, seed + 7),
        "diag" => p.D,
        "dist" => Math.Sqrt((p.X - fw / 2) * (p.X - fw / 2) + (p.Y - fh / 2) * (p.Y - fh / 2)),
        _ => i,
    };

    /// <summary>Formas de la escena en t∈[0,1] para una superficie w×h (paridad con sceneFrame de la web).</summary>
    public static List<ScenePiece> Frame(SceneSpec scene, double t, double w, double h)
    {
        var output = new List<ScenePiece>();
        double m = Math.Min(w, h), diag = Math.Sqrt(w * w + h * h);
        for (var li = 0; li < scene.Layers.Length; li++)
        {
            var l = scene.Layers[li];
            double fw = l.Angle != 0 ? diag : w, fh = l.Angle != 0 ? diag : h;
            var seed = l.Seed ?? li * 31;
            var pieces = Layout(l, fw, fh, m, seed);
            var lt = Clamp01((t - l.At[0]) / Math.Max(1e-6, l.At[1] - l.At[0]));
            var frameRot = l.Angle + l.Spin * lt;
            var fr = frameRot * Math.PI / 180;
            double cos = Math.Cos(fr), sin = Math.Sin(fr);
            var st = Math.Min(0.95, l.Stagger);
            var ranks = new double[pieces.Count];
            var maxRank = 0.0;
            for (var i = 0; i < pieces.Count; i++)
            {
                ranks[i] = Rank(l.Order, pieces[i], i, pieces.Count, fw, fh, seed);
                maxRank = Math.Max(maxRank, ranks[i]);
            }
            if (maxRank == 0) maxRank = 1;
            for (var i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                var u = Clamp01((lt - st * ranks[i] / maxRank) / (1 - st));
                var f = Sample(l.K, u, l.Ease);
                double dx = f[1], dy = f[2], sx = f[3], sy = f[4], r = f[5], a = f[6];
                var alpha = l.Alpha * a;
                var scale = 1 + l.Jit[3] * (Hash(i, seed + 4) * 2 - 1);
                double pw = p.W * scale * sx, ph = p.H * scale * sy;
                if (alpha <= 0.002 || pw <= 0.01 || ph <= 0.01) continue;
                var px = p.X + l.Jit[0] * (Hash(i, seed + 1) * 2 - 1) * fw;
                var py = p.Y + l.Jit[1] * (Hash(i, seed + 2) * 2 - 1) * fh;
                double ox, oy;
                if (l.Radial)
                {
                    double vx = p.X - fw / 2, vy = p.Y - fh / 2;
                    var len = Math.Sqrt(vx * vx + vy * vy);
                    if (len < 1e-6) { vx = Math.Cos(p.Rot * Math.PI / 180); vy = Math.Sin(p.Rot * Math.PI / 180); }
                    else { vx /= len; vy /= len; }
                    var unit = Math.Abs(vx) * fw + Math.Abs(vy) * fh;
                    ox = (vx * dx - vy * dy) * unit;
                    oy = (vy * dx + vx * dy) * unit;
                }
                else
                {
                    ox = dx * fw;
                    oy = dy * fh;
                }
                if (l.Alt && i % 2 == 1) { ox = -ox; oy = -oy; }
                double lx = px + ox - fw / 2, ly = py + oy - fh / 2;
                output.Add(new ScenePiece(l.Shape, l.Color, Math.Min(1, alpha),
                    w / 2 + lx * cos - ly * sin, h / 2 + lx * sin + ly * cos, pw, ph,
                    frameRot + p.Rot + l.Jit[2] * (Hash(i, seed + 3) * 2 - 1) + r, l.Sw));
            }
        }
        return output;
    }
}
