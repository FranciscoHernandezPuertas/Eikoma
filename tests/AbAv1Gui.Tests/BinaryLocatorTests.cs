using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

public class BinaryLocatorTests
{
    private static readonly string Exe = OperatingSystem.IsWindows() ? "ffmpeg.exe" : "ffmpeg";

    private static string DirWithFfmpeg()
    {
        var dir = Directory.CreateTempSubdirectory("abav1-bin-").FullName;
        File.WriteAllBytes(Path.Combine(dir, Exe), []);
        return dir;
    }

    [Fact]
    public void Find_PrefersAppDir_ThenConfigured_ThenPath()
    {
        string app = DirWithFfmpeg(), configured = DirWithFfmpeg(), onPath = DirWithFfmpeg();
        var pathEnv = string.Join(Path.PathSeparator, Path.Combine(onPath, "missing"), onPath);

        Assert.Equal(Path.Combine(app, Exe), BinaryLocator.Find(Tool.Ffmpeg, configured, app, pathEnv));
        File.Delete(Path.Combine(app, Exe));
        Assert.Equal(Path.Combine(configured, Exe), BinaryLocator.Find(Tool.Ffmpeg, configured, app, pathEnv));
        Assert.Equal(Path.Combine(onPath, Exe), BinaryLocator.Find(Tool.Ffmpeg, null, app, pathEnv));
    }

    [Fact]
    public void Find_ReturnsNull_WhenMissing()
    {
        var empty = Directory.CreateTempSubdirectory("abav1-bin-").FullName;
        Assert.Null(BinaryLocator.Find(Tool.AbAv1, empty, empty, empty));
    }
}
