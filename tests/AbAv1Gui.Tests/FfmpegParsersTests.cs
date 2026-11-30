using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

public class FfmpegParsersTests
{
    [Theory]
    [InlineData(30)]
    [InlineData(0)]
    public void Plan_ShortOrUnknownDuration_UsesWholeFile(double seconds)
    {
        var plan = SampleSet.Plan(TimeSpan.FromSeconds(seconds));
        Assert.True(plan.WholeFile);
        Assert.Equal([0.0], plan.Starts);
    }

    [Fact]
    public void Plan_24Minutes_TwoSamplesSpread()
    {
        var plan = SampleSet.Plan(TimeSpan.FromSeconds(1440));
        Assert.False(plan.WholeFile);
        Assert.Equal([470.0, 950.0], plan.Starts);
        Assert.Equal(20, plan.Duration);
    }

    [Fact]
    public void Plan_60Seconds_OneSampleInMiddle() => Assert.Equal([20.0], SampleSet.Plan(TimeSpan.FromSeconds(60)).Starts);

    [Fact]
    public void VmafScore_ParsesLibvmafLine()
    {
        Assert.Equal(94.331059, FfmpegParsers.VmafScore("[Parsed_libvmaf_4 @ 0000021d] VMAF score: 94.331059"));
        Assert.Null(FfmpegParsers.VmafScore("frame=  480 fps=120"));
    }

    [Fact]
    public void Progress_EmitsPercentFpsEta()
    {
        var progress = new FfmpegParsers.Progress(TimeSpan.FromSeconds(120));
        Assert.Null(progress.Feed("out_time_us=30000000"));
        Assert.Null(progress.Feed("fps=120.5"));
        Assert.Null(progress.Feed("speed=2.00x"));
        Assert.Equal(new EncodeProgress(25, 120.5, "0:45"), progress.Feed("progress=continue"));
    }

    [Fact]
    public void Progress_UnknownSpeed_EmptyEta()
    {
        var progress = new FfmpegParsers.Progress(TimeSpan.FromSeconds(100));
        progress.Feed("out_time_us=N/A");
        progress.Feed("speed=N/A");
        Assert.Equal(new EncodeProgress(0, 0, ""), progress.Feed("progress=continue"));
    }
}
