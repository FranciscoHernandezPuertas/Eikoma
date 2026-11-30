using AbAv1Gui.Core.Naming;

namespace AbAv1Gui.Tests;

public class LibraryScannerTests
{
    private static string Folder(params string[] files)
    {
        var dir = Directory.CreateTempSubdirectory("abav1-scan-").FullName;
        foreach (var f in files)
        {
            var full = Path.Combine(dir, f);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllBytes(full, []);
        }
        return dir;
    }

    [Fact]
    public void Scan_SkipsOriginalsWithFinalOutput_AndGeneratedFiles()
    {
        var dir = Folder("a.mkv", "a.av1-VMAF95-P8.mkv", "b.mp4", "b.av1.mkv", "c.mkv", "c.partial.mkv",
            "d.txt", "e «x».webm", "e «x».hevc-VMAF95-Q22.mkv", "f.clean.mkv");
        var found = LibraryScanner.Scan(dir, new HashSet<string>()).Select(Path.GetFileName);
        Assert.Equal(["c.mkv"], found);
    }

    [Fact]
    public void Scan_NaturalOrder()
    {
        var dir = Folder("S01E10.mkv", "S01E2.mkv", "S01E1.mkv");
        var found = LibraryScanner.Scan(dir, new HashSet<string>()).Select(Path.GetFileName);
        Assert.Equal(["S01E1.mkv", "S01E2.mkv", "S01E10.mkv"], found);
    }

    [Fact]
    public void Scan_SkipsDoneSources_AndRecurses()
    {
        var dir = Folder("a.mkv", Path.Combine("sub", "b.mkv"));
        var found = LibraryScanner.Scan(dir, new HashSet<string> { Path.Combine(dir, "a.mkv") });
        Assert.Equal([Path.Combine(dir, "sub", "b.mkv")], found);
    }

    [Fact]
    public void Scan_SkipsHiddenAndSystemFolders()
    {
        var dir = Folder("a.mkv", Path.Combine(".hidden", "b.mkv"), Path.Combine("bin", "c.mkv"));
        if (OperatingSystem.IsWindows())
        {
            new DirectoryInfo(Path.Combine(dir, "bin")).Attributes |= FileAttributes.Hidden | FileAttributes.System;
            new DirectoryInfo(Path.Combine(dir, ".hidden")).Attributes |= FileAttributes.Hidden;
        }
        var found = LibraryScanner.Scan(dir, new HashSet<string>()).Select(Path.GetFileName);
        Assert.Equal(OperatingSystem.IsWindows() ? ["a.mkv"] : ["a.mkv", "c.mkv"], found);
    }

    [Fact]
    public void Scan_SkipsOriginalsWithAv1GpuOutput()
    {
        var dir = Folder("a.mkv", "a.av1-VMAF95-Q120.mkv");
        Assert.Empty(LibraryScanner.Scan(dir, new HashSet<string>()));
    }
}
