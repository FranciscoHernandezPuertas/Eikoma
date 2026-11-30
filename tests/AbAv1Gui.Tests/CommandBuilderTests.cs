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
}
