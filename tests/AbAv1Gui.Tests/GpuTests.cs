using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

public class GpuTests
{
    [Fact]
    public void Pick_PrefersNvencThenAmfThenQsv()
    {
        var caps = new GpuCapabilities(["hevc_qsv", "hevc_amf", "av1_qsv"], null, []);
        Assert.Equal("hevc_amf", caps.Pick(EncodeMode.HevcGpu));
        Assert.Equal("av1_qsv", caps.Pick(EncodeMode.Av1Gpu));
        Assert.True(caps.Supports(EncodeMode.HevcGpu));
    }

    [Fact]
    public void Pick_Av1Cpu_IsNull_AndAlwaysSupported()
    {
        Assert.Null(GpuCapabilities.None.Pick(EncodeMode.Av1Cpu));
        Assert.True(GpuCapabilities.None.Supports(EncodeMode.Av1Cpu));
        Assert.False(GpuCapabilities.None.Supports(EncodeMode.HevcGpu));
    }

    [Fact]
    public async Task Detect_UsesExitCodes()
    {
        var tools = new FakeTools(new FakeFiles())
        {
            FfmpegExit = args => args.Contains("hevc_amf") || args.Contains(GpuProbe.DecoderCandidates()[0]) || args.Contains("libx264") ? 0 : 1,
        };
        var sample = Path.Combine(Path.GetTempPath(), $"abav1-probe-{Guid.NewGuid():N}.mkv");

        var caps = await GpuProbe.DetectAsync(tools, ["Tarjeta X"], sample, CancellationToken.None);

        Assert.Equal(["hevc_amf"], caps.Encoders);
        Assert.Equal(GpuProbe.DecoderCandidates()[0], caps.Decoder);
        Assert.Equal(["Tarjeta X"], caps.AdapterNames);
    }

    [SkippableFact]
    public async Task Detect_RealMachine_DoesNotThrow()
    {
        Skip.If(BinaryLocator.Find(Tool.Ffmpeg, null) is null, "falta ffmpeg");
        var sample = Path.Combine(Path.GetTempPath(), $"abav1-probe-{Guid.NewGuid():N}.mkv");
        var caps = await GpuProbe.DetectAsync(new ProcessToolRunner(() => new AppSettings()), GpuNames.Get(), sample,
            CancellationToken.None);
        Assert.NotNull(caps.Encoders);
        Assert.NotNull(caps.AdapterNames);
        Assert.False(File.Exists(sample));
    }

    [Fact]
    public async Task Detect_ProbesWithTheRealQualityArgs()
    {
        var tools = new FakeTools(new FakeFiles()) { FfmpegExit = _ => 0 };
        await GpuProbe.DetectAsync(tools, [], Path.Combine(Path.GetTempPath(), $"p-{Guid.NewGuid():N}.mkv"), CancellationToken.None);
        var amfProbe = tools.Calls.Single(c => c.Args.Contains("hevc_amf")).Args;
        Assert.Contains("-qp_i", amfProbe);
        Assert.Contains("-high_motion_quality_boost_enable", amfProbe);
    }

    [Fact]
    public async Task Detect_HangingEncoder_TimesOutAsUnavailable()
    {
        var tools = new FakeTools(new FakeFiles())
        {
            FfmpegExit = _ => 0,
            FfmpegHang = args => args.Contains("av1_nvenc"),
        };
        var caps = await GpuProbe.DetectAsync(tools, [], Path.Combine(Path.GetTempPath(), $"p-{Guid.NewGuid():N}.mkv"),
            CancellationToken.None, TimeSpan.FromMilliseconds(200)).WaitAsync(TimeSpan.FromSeconds(10));
        Assert.DoesNotContain("av1_nvenc", caps.Encoders);
        Assert.Contains("hevc_amf", caps.Encoders);
    }
}
