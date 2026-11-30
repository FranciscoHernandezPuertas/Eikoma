namespace AbAv1Gui.Core.Gpu;

/// <summary>Duration = 0 y WholeFile: la "muestra" es el archivo entero (sin -ss ni -t).</summary>
public sealed record SamplePlan(IReadOnlyList<double> Starts, double Duration, bool WholeFile);

/// <summary>Dónde tomar las muestras de 20 s: misma regla que ab-av1 (una cada 12 min, mínimo una).</summary>
public static class SampleSet
{
    public const double SampleSeconds = 20;
    private const double SampleEverySeconds = 720;

    public static SamplePlan Plan(TimeSpan duration)
    {
        var d = duration.TotalSeconds;
        if (d <= SampleSeconds * 2) return new SamplePlan([0], 0, WholeFile: true);
        var n = Math.Max(1, (int)Math.Round(d / SampleEverySeconds));
        var starts = Enumerable.Range(0, n)
            .Select(i => Math.Clamp(d * (i + 1) / (n + 1) - SampleSeconds / 2, 0, d - SampleSeconds))
            .Select(s => Math.Round(s, 3))
            .ToList();
        return new SamplePlan(starts, SampleSeconds, WholeFile: false);
    }
}
