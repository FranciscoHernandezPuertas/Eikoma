using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

public class DesktopSafetyTests
{
    [Fact]
    public void SingleInstance_SecondAcquireFails_UntilReleased()
    {
        var dir = Directory.CreateTempSubdirectory("abav1-lock-").FullName;
        using (var first = SingleInstance.TryAcquire(dir))
        {
            Assert.NotNull(first);
            Assert.Null(SingleInstance.TryAcquire(dir));
        }
        using var again = SingleInstance.TryAcquire(dir);
        Assert.NotNull(again);
    }

    [SkippableFact]
    public async Task PauseBeforeStart_HoldsNewProcessUntilResume()
    {
        Skip.IfNot(OperatingSystem.IsWindows() || OperatingSystem.IsLinux(), "solo Windows/Linux");
        Skip.If(BinaryLocator.Find(Tool.Ffmpeg, null) is null, "falta ffmpeg");
        var runner = new ProcessToolRunner(() => new AppSettings());
        runner.SuspendAll();
        var run = runner.RunAsync(Tool.Ffmpeg,
            ["-hide_banner", "-f", "lavfi", "-i", "testsrc2=size=320x240:rate=24", "-t", "2", "-f", "null", "-"], null, null,
            CancellationToken.None);
        await Task.Delay(3000);
        Assert.False(run.IsCompleted);
        runner.ResumeAll();
        var result = await run.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal(0, result.ExitCode);
    }
}
