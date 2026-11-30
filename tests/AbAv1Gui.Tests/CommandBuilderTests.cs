using AbAv1Gui.Core.Gpu;
using System.Globalization;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

public class CommandBuilderTests
{
    [Fact]
    public void CrfSearch_DefaultProfile_ExactArgs() =>
        Assert.Equal(
            ["crf-search", "-i", "in.mkv", "--preset", "8", "--min-vmaf", "95", "--max-encoded-percent", "80",
             "--temp-dir", "T", "--stdout-format", "json"],
            CommandBuilder.CrfSearch("in.mkv", new EncodeProfile(), 95, "T", null));

    [Fact]
    public void Encode_OpusDownmixGrain_ExactArgs() =>
        Assert.Equal(
            ["encode", "-i", "in.mkv", "--crf", "28", "--preset", "6", "-o", "out.partial.mkv",
             "--svt", "film-grain=8", "--svt", "lp=4", "--acodec", "libopus", "--downmix-to-stereo"],
            CommandBuilder.Encode("in.mkv", new EncodeProfile(Preset: 6, Audio: AudioMode.Opus, DownmixStereo: true, FilmGrain: 8),
                28, "out.partial.mkv", 4));

    [Fact]
    public void Numbers_UseInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("es-ES");
        try
        {
            var args = CommandBuilder.Encode("i", new EncodeProfile(), 27.5, "o", null);
            Assert.Contains("27.5", args);
            Assert.Contains("94.5", CommandBuilder.CrfSearch("i", new EncodeProfile(), 94.5, "T", null));
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Fact]
    public void CleanupAttempts_AreTheThreeScriptCommands()
    {
        var attempts = CommandBuilder.CleanupAttempts("in.mkv", "out.clean.mkv", "matroska");
        Assert.Equal(3, attempts.Count);
        Assert.All(attempts, a => { Assert.Equal(["-y", "-i", "in.mkv"], a.Take(3)); Assert.Equal("out.clean.mkv", a[^1]); });
        Assert.Contains("-0:t", attempts[1]);
        Assert.Contains("matroska", attempts[1]);
        Assert.Contains("libx264", attempts[2]);
    }

    [Fact]
    public void Probe_Args() =>
        Assert.Equal(["-v", "error", "-print_format", "json", "-show_format", "-show_streams", "in.mkv"], CommandBuilder.Probe("in.mkv"));

    [Fact]
    public void HevcAmf_ExactArgs() =>
        Assert.Equal(
            ["-c:v", "hevc_amf", "-usage", "transcoding", "-quality", "quality", "-rc", "cqp", "-qp_i", "28", "-qp_p", "28",
             "-high_motion_quality_boost_enable", "1", "-pix_fmt", "p010le", "-profile:v", "main10"],
            HwEncoders.QualityArgs("hevc_amf", 28));

    [Fact]
    public void Av1Amf_HasQpB_NoHevcProfile()
    {
        var args = HwEncoders.QualityArgs("av1_amf", 120);
        Assert.Contains("-qp_b", args);
        Assert.DoesNotContain("main10", args);
        Assert.Equal("p010le", args[args.ToList().IndexOf("-pix_fmt") + 1]);
    }

    [Fact]
    public void HevcNvenc_ExactArgs() =>
        Assert.Equal(
            ["-c:v", "hevc_nvenc", "-preset", "p7", "-tune", "hq", "-multipass", "fullres", "-rc", "constqp", "-qp", "24",
             "-spatial-aq", "1", "-temporal-aq", "1", "-bf", "4", "-b_ref_mode", "middle", "-pix_fmt", "p010le", "-profile:v", "main10"],
            HwEncoders.QualityArgs("hevc_nvenc", 24));

    [Fact]
    public void HevcQsv_UsesGlobalQuality() =>
        Assert.Equal(["-c:v", "hevc_qsv", "-preset", "veryslow", "-global_quality", "25", "-pix_fmt", "p010le", "-profile:v", "main10"],
            HwEncoders.QualityArgs("hevc_qsv", 25));

    [Theory]
    [InlineData("hevc_amf", 0, 51)]
    [InlineData("hevc_nvenc", 0, 51)]
    [InlineData("av1_amf", 0, 255)]
    [InlineData("av1_nvenc", 0, 255)]
    [InlineData("av1_qsv", 1, 51)]
    public void QpRanges(string encoder, int min, int max) => Assert.Equal((min, max), HwEncoders.QpRange(encoder));

    [Fact]
    public void CrfSearchAndEncode_WithGpuDecode_AddEncInput()
    {
        Assert.Equal(["--enc-input", "hwaccel=d3d11va"],
            CommandBuilder.CrfSearch("i", new EncodeProfile(), 95, "T", null, "d3d11va").TakeLast(2));
        Assert.Contains("hwaccel=d3d11va", CommandBuilder.Encode("i", new EncodeProfile(), 30, "o", null, "d3d11va"));
    }

    [Fact]
    public void ExtractSample_WholeFile_NoSeek()
    {
        Assert.Equal(["-y", "-i", "in.mkv", "-map", "0:v:0", "-c", "copy", "-an", "-sn", "-dn", "s.mkv"],
            CommandBuilder.ExtractSample("in.mkv", 0, 0, wholeFile: true, "s.mkv"));
        Assert.Equal(["-y", "-ss", "470", "-i", "in.mkv", "-t", "20", "-map", "0:v:0", "-c", "copy", "-an", "-sn", "-dn", "s.mkv"],
            CommandBuilder.ExtractSample("in.mkv", 470, 20, wholeFile: false, "s.mkv"));
    }

    [Fact]
    public void HwEncodeSample_WithDecoder()
    {
        var args = CommandBuilder.HwEncodeSample("s.mkv", "hevc_amf", 30, "s.q30.mkv", "d3d11va");
        Assert.Equal(["-y", "-hwaccel", "d3d11va", "-i", "s.mkv", "-map", "0:v:0"], args.Take(7));
        Assert.Equal("s.q30.mkv", args[^1]);
    }

    [Fact]
    public void Vmaf_FilterGraph() =>
        Assert.Equal(
            ["-hide_banner", "-i", "d.mkv", "-i", "r.mkv", "-lavfi",
             "[0:v]format=yuv420p10le,setpts=PTS-STARTPTS[d];[1:v]format=yuv420p10le,setpts=PTS-STARTPTS[r];[d][r]libvmaf=n_threads=8",
             "-f", "null", "-"],
            CommandBuilder.Vmaf("d.mkv", "r.mkv", 8));

    [Fact]
    public void HwEncodeFull_MapsAllStreams_AndProgress()
    {
        var args = CommandBuilder.HwEncodeFull("in.mkv", new EncodeProfile(Audio: AudioMode.Opus, DownmixStereo: true), "hevc_amf", 22, "o.partial.mkv", null);
        Assert.Equal(["-y", "-i", "in.mkv", "-map", "0:v:0", "-map", "0:a?", "-map", "0:s?", "-map", "0:t?",
            "-map_metadata", "0", "-map_chapters", "0", "-c", "copy"], args.Take(17));
        Assert.Contains("hevc_amf", args);
        Assert.Equal(["-c:a", "libopus", "-ac", "2", "-progress", "pipe:1", "-nostats", "o.partial.mkv"], args.TakeLast(8));
    }

    [Fact]
    public void HwEncodeFull_DownmixWithCopyAudio_ReencodesToOpus()
    {
        var args = CommandBuilder.HwEncodeFull("in.mkv", new EncodeProfile(Audio: AudioMode.Copy, DownmixStereo: true), "hevc_amf", 22, "o.mkv", null);
        Assert.Equal(["-c:a", "libopus", "-ac", "2"], args.SkipWhile(a => a != "-c:a").Take(4));
    }
}
