using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

public class QpSearchTests
{
    private sealed class Evaluator
    {
        public int Calls;
        public Task<QpScore> Evaluate(int qp)
        {
            Calls++;
            return Task.FromResult(new QpScore(100 - qp * 0.5, 100 - qp * 1.5));
        }
    }

    private static Task<(IReadOnlyList<SampleDone> Samples, SearchDone? Done, SearchError? Error)> Run(
        Evaluator e, double target, double maxPercent = 80, Dictionary<int, QpScore>? cache = null, List<SampleDone>? seen = null) =>
        QpSearch.RunAsync(e.Evaluate, cache ?? new(), 0, 51, target, maxPercent, s => seen?.Add(s));

    [Fact]
    public async Task Search_FindsHighestPassingQp()
    {
        var seen = new List<SampleDone>();
        var (samples, done, error) = await Run(new Evaluator(), 90, seen: seen);
        Assert.Null(error);
        Assert.Equal(20, done!.Crf);
        Assert.Equal(90, done.Vmaf);
        Assert.Equal(70, done.PredictedPercent);
        Assert.Equal(samples, seen);
    }

    [Fact]
    public async Task Search_TooBig_ReturnsErrorWithReachingSamples()
    {
        var (samples, done, error) = await Run(new Evaluator(), 90, maxPercent: 50);
        Assert.Null(done);
        Assert.NotNull(error);
        Assert.Contains(samples, s => s.Vmaf >= 90 && s.PredictedPercent > 50);
    }

    [Fact]
    public async Task Search_NothingReaches_ErrorAndCacheReused()
    {
        var e = new Evaluator();
        var cache = new Dictionary<int, QpScore>();
        var first = await Run(e, 101, cache: cache);
        Assert.Equal("Failed to find a suitable crf", first.Error!.Message);
        var callsAfterFirst = e.Calls;

        var second = await Run(e, 100.5, cache: cache);
        Assert.NotNull(second.Error);
        Assert.True(e.Calls - callsAfterFirst < callsAfterFirst, $"{e.Calls - callsAfterFirst} nuevas frente a {callsAfterFirst}");
        Assert.Contains(second.Samples, s => s.FromCache);
    }

    [Fact]
    public async Task Search_UsesAtMostLog2Evaluations()
    {
        var e = new Evaluator();
        await Run(e, 90);
        Assert.True(e.Calls <= 7, $"{e.Calls} evaluaciones");
    }
}
