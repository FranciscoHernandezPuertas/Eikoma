using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Core.Gpu;

/// <summary>VMAF medio de las muestras y tamaño previsto (% del original) para un QP.</summary>
public sealed record QpScore(double Vmaf, double Percent);

/// <summary>
/// Búsqueda de calidad para codificadores por hardware (ab-av1 no traduce su CRF al QP de AMF/NVENC/QSV):
/// bisección del QP más alto cuyo VMAF alcanza el objetivo. Emite los mismos eventos que ab-av1 para que
/// RuleEngine, la cola y la gráfica no distingan la ruta. SampleDone.Crf lleva el QP.
/// </summary>
public static class QpSearch
{
    public static async Task<(IReadOnlyList<SampleDone> Samples, SearchDone? Done, SearchError? Error)> RunAsync(
        Func<int, Task<QpScore>> evaluate, IDictionary<int, QpScore> cache, int minQp, int maxQp,
        double targetVmaf, double maxPercent, Action<SampleDone> onSample)
    {
        var samples = new List<SampleDone>();
        int? best = null;
        int lo = minQp, hi = maxQp;
        while (lo <= hi)
        {
            var mid = lo + (hi - lo) / 2;
            var fromCache = cache.TryGetValue(mid, out var score);
            if (!fromCache)
            {
                score = await evaluate(mid);
                cache[mid] = score;
            }
            var sample = new SampleDone(mid, score!.Vmaf, 0, score.Percent, fromCache);
            samples.Add(sample);
            onSample(sample);

            if (score.Vmaf >= targetVmaf) { best = mid; lo = mid + 1; }
            else hi = mid - 1;
        }

        if (best is not { } qp || cache[qp].Percent > maxPercent)
            return (samples, null, new SearchError("Failed to find a suitable crf"));
        return (samples, new SearchDone(qp, cache[qp].Vmaf, 0, cache[qp].Percent), null);
    }
}
