using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

public class AbAv1ParserTests
{
    internal static string[] Fixture(string name) => File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    [Fact]
    public void ParseStdout_FailFixture_SixSamplesThenError()
    {
        var events = Fixture("crf-search-fail.jsonl").Select(AbAv1Parser.ParseStdout).ToList();
        Assert.Equal(6, events.OfType<SampleDone>().Count());
        var first = Assert.IsType<SampleDone>(events[0]);
        Assert.Equal(37.5, first.Crf);
        Assert.Equal(88.48, first.Vmaf, 2);
        Assert.Equal(9396000, first.PredictedSize);
        Assert.Equal(39.68, first.PredictedPercent, 2);
        Assert.False(first.FromCache);
        Assert.Equal("Failed to find a suitable crf", Assert.IsType<SearchError>(events[^1]).Message);
    }

    [Fact]
    public void ParseStdout_OkFixture_SearchDoneWithCrf49_75()
    {
        var done = Fixture("crf-search-ok.jsonl").Select(AbAv1Parser.ParseStdout).OfType<SearchDone>().Single();
        Assert.Equal(49.75, done.Crf);
        Assert.Equal(80.06, done.Vmaf, 2);
    }

    [Fact]
    public void ParseStderr_Progress() =>
        Assert.Equal(new EncodeProgress(48, 167, "18 seconds"), AbAv1Parser.ParseStderr(Fixture("encode-stderr.txt")[1]));

    [Fact]
    public void ParseStderr_EncodedLine() =>
        Assert.Equal(new EncodeDone(145.92, 27), AbAv1Parser.ParseStderr(Fixture("encode-stderr.txt")[3]));

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"type\":\"unknown\"}")]
    public void ParseStdout_GarbageReturnsNull(string line) => Assert.Null(AbAv1Parser.ParseStdout(line));

    [Theory]
    [InlineData("[h264] Invalid default display window", true)]
    [InlineData("Error: Could not write header for output file", true)]
    [InlineData("ffmpeg exit code -1094995529", true)]
    [InlineData("incorrect codec parameters ?", true)]
    [InlineData("48%, 167 fps, eta 18 seconds", false)]
    public void IsMetadataError_DetectsScriptPatterns(string line, bool expected) =>
        Assert.Equal(expected, AbAv1Parser.IsMetadataError(line));
}
