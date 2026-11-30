using AbAv1Gui.Core.Verify;

namespace AbAv1Gui.Tests;

public class MediaVerifierTests
{
    private static MediaInfo Fixture() =>
        MediaVerifier.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ffprobe.json")));

    [Fact]
    public void Parse_CountsStreams_IgnoresAttachments()
    {
        var info = Fixture();
        Assert.Equal((1, 2, 1), (info.Video, info.Audio, info.Subtitle));
        Assert.Equal(5.02322, info.Duration.TotalSeconds, 3);
        Assert.Equal("matroska,webm", info.FormatName);
    }

    [Fact]
    public void Check_OkWithin1s() =>
        Assert.Null(MediaVerifier.Check(Fixture(), Fixture() with { Duration = Fixture().Duration + TimeSpan.FromSeconds(0.9) }));

    [Fact]
    public void Check_FailsOnDurationDiff() =>
        Assert.StartsWith("reason.verifyDuration", MediaVerifier.Check(Fixture(), Fixture() with { Duration = TimeSpan.FromSeconds(3) }));

    [Fact]
    public void Check_FailsOnMissingAudio() =>
        Assert.StartsWith("reason.verifyStreams", MediaVerifier.Check(Fixture(), Fixture() with { Audio = 1 }));

    [Fact]
    public void Check_FailsWithoutVideo() =>
        Assert.StartsWith("reason.verifyStreams", MediaVerifier.Check(Fixture(), Fixture() with { Video = 0 }));
}
