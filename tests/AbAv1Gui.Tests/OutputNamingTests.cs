using AbAv1Gui.Core.Naming;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Tests;

public class OutputNamingTests
{
    // Raíz absoluta en cualquier sistema ("D:" sería una ruta relativa en Linux y macOS).
    private static readonly string Root = Path.GetTempPath();

    private static QueueItem Item(string source, string root) => new() { SourcePath = source, ScanRoot = root };

    [Fact]
    public void FinalPath_DefaultTemplate()
    {
        var source = Path.Combine(Root, "S", "Ep «1».mkv");
        var path = OutputNaming.FinalPath(Item(source, Path.Combine(Root, "S")), new AppSettings(), 95.7, _ => false);
        Assert.Equal(Path.Combine(Root, "S", "Ep «1».av1-VMAF95-P8.mkv"), path);
    }

    [Fact]
    public void Render_AvoidsExistingFile()
    {
        var source = Path.Combine(Root, "S", "a.mkv");
        var taken = Path.Combine(Root, "S", "a.av1-VMAF95-P8.mkv");
        var path = OutputNaming.FinalPath(Item(source, Path.Combine(Root, "S")), new AppSettings(), 95, p => p == taken);
        Assert.Equal(Path.Combine(Root, "S", "a.av1-VMAF95-P8 (2).mkv"), path);
    }

    [Fact]
    public void PartialPathFor_InsertsPartial() =>
        Assert.Equal(Path.Combine("a", "b.av1-VMAF95-P8.partial.mkv"),
            OutputNaming.PartialPathFor(Path.Combine("a", "b.av1-VMAF95-P8.mkv")));

    [Fact]
    public void OutputDirectory_Mirror_ReplicatesTree()
    {
        var root = Directory.CreateTempSubdirectory("abav1-in-").FullName;
        var mirror = Directory.CreateTempSubdirectory("abav1-out-").FullName;
        var settings = new AppSettings { Destination = OutputDestination.Mirror, MirrorRoot = mirror };
        var dir = OutputNaming.OutputDirectory(Item(Path.Combine(root, "S1", "a.mkv"), root), settings);
        Assert.Equal(Path.Combine(mirror, "S1"), dir);
        Assert.True(Directory.Exists(dir));
    }

    [Theory]
    [InlineData("hevc_amf", 28, "a.hevc-VMAF95-Q28.mkv")]
    [InlineData("av1_nvenc", 120, "a.av1-VMAF95-Q120.mkv")]
    public void FinalPath_GpuTemplate(string encoder, double qp, string expected)
    {
        var item = Item(Path.Combine(Root, "S", "a.mkv"), Path.Combine(Root, "S"));
        item.Encoder = encoder;
        item.FoundCrf = qp;
        Assert.Equal(Path.Combine(Root, "S", expected), OutputNaming.FinalPath(item, new AppSettings(), 95.4, _ => false));
    }
}
