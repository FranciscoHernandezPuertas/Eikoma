using AbAv1Gui.Core.Rules;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

public class RuleEngineTests
{
    private static SampleDone S(double crf, double vmaf, double percent) => new(crf, vmaf, 1000, percent, false);
    private static readonly SearchError Failed = new("Failed to find a suitable crf");

    [Fact]
    public void AfterSearch_Done_Encodes()
    {
        var r = new SearchResult([], new SearchDone(30, 95.4, 1, 40), null, 0);
        var d = RuleEngine.AfterSearch(r, 95, new EncodeProfile());
        Assert.Equal(new RuleDecision(RuleAction.Encode, Crf: 30, Vmaf: 95.4), d);
    }

    [Fact]
    public void AfterSearch_VmafReachedButTooBig_IsNotWorth()
    {
        var samples = AbAv1ParserTests.Fixture("crf-search-fail.jsonl").Select(AbAv1Parser.ParseStdout).OfType<SampleDone>().ToList();
        var d = RuleEngine.AfterSearch(new SearchResult(samples, null, Failed, 1), 95, new EncodeProfile());
        Assert.Equal(RuleAction.NotWorth, d.Action);
        Assert.Contains("139", d.Reason);
    }

    [Fact]
    public void AfterSearch_VmafNotReached_LowersByOne()
    {
        var d = RuleEngine.AfterSearch(new SearchResult([S(20, 93, 30), S(10, 94.5, 50)], null, Failed, 1), 95, new EncodeProfile());
        Assert.Equal(RuleAction.RetryLowerVmaf, d.Action);
        Assert.Equal(94, d.NewTarget);
    }

    [Fact]
    public void AfterSearch_FloorExhausted_Skip()
    {
        var d = RuleEngine.AfterSearch(new SearchResult([S(10, 91, 50)], null, Failed, 1), 92, new EncodeProfile());
        Assert.Equal(RuleAction.Skip, d.Action);
        Assert.Contains("92", d.Reason);
    }

    [Fact]
    public void AfterSearch_FloorExhausted_UseBest_PicksHighestVmafWithinSize()
    {
        var profile = new EncodeProfile(OnFloorExhausted: FloorExhaustedAction.UseBest);
        var r = new SearchResult([S(30, 88, 20), S(20, 90.5, 60), S(10, 91.5, 95)], null, Failed, 1);
        Assert.Equal(new RuleDecision(RuleAction.Encode, Crf: 20, Vmaf: 90.5), RuleEngine.AfterSearch(r, 92, profile));
    }

    [Fact]
    public void AfterSearch_FloorExhausted_UseBest_NothingWithinSize_IsNotWorth()
    {
        var profile = new EncodeProfile(OnFloorExhausted: FloorExhaustedAction.UseBest);
        var r = new SearchResult([S(10, 91.5, 95)], null, Failed, 1);
        Assert.Equal(RuleAction.NotWorth, RuleEngine.AfterSearch(r, 92, profile).Action);
    }

    [Fact]
    public void AfterSearch_CrashWithoutEvents_DelegatesToFailure()
    {
        var r = new SearchResult([], null, null, 3);
        Assert.Equal(RuleAction.Fail, RuleEngine.AfterSearch(r, 95, new EncodeProfile()).Action);
    }

    [Fact]
    public void AfterFailure_MetadataError_CleansOnce_ThenFails()
    {
        string[] tail = ["...", "Could not write header for output file #0", ""];
        Assert.Equal(RuleAction.CleanAndRetry, RuleEngine.AfterFailure(1, tail, alreadyCleaned: false).Action);
        var second = RuleEngine.AfterFailure(1, tail, alreadyCleaned: true);
        Assert.Equal(RuleAction.Fail, second.Action);
        Assert.Equal("reason.exitCode|1|Could not write header for output file #0", second.Reason);
    }
}
