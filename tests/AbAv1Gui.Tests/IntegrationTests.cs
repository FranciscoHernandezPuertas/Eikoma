using System.Diagnostics;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Runner;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

/// <summary>Ruta CPU real de principio a fin. Se omite si ab-av1, ffmpeg o ffprobe no están instalados.</summary>
public class IntegrationTests
{
    private static string? Find(Tool tool) =>
        BinaryLocator.Find(tool, null, AppContext.BaseDirectory, Environment.GetEnvironmentVariable("PATH"));

    [SkippableFact]
    public async Task Integration_CpuPath_EndToEnd()
    {
        var ffmpeg = Find(Tool.Ffmpeg);
        Skip.If(ffmpeg is null || Find(Tool.AbAv1) is null || Find(Tool.Ffprobe) is null, "faltan ab-av1, ffmpeg o ffprobe");

        var dir = Path.Combine(Directory.CreateTempSubdirectory("abav1-int-").FullName, "Serie «x»");
        Directory.CreateDirectory(dir);
        var source = Path.Combine(dir, "Ep «1».mkv");
        var gen = Process.Start(new ProcessStartInfo(ffmpeg!)
        {
            ArgumentList =
            {
                "-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=size=640x360:rate=24",
                "-f", "lavfi", "-i", "sine=f=440", "-t", "40", "-c:v", "libx264", "-crf", "16", "-c:a", "aac", source,
            },
        })!;
        await gen.WaitForExitAsync();
        Assert.Equal(0, gen.ExitCode);

        var settings = new AppSettings { Profile = new EncodeProfile(Preset: 12, MinVmaf: 80), TempDir = Path.GetTempPath() };
        var queue = new EncodeQueue();
        var item = queue.Add(source, dir, settings.Profile, new FileInfo(source).Length);
        var runner = new QueueRunner(queue, () => settings, new ProcessToolRunner(() => settings), new SystemFileOps(), () => { });
        var log = new List<string>();
        runner.Log += (_, line) => log.Add(line);

        await runner.RunAsync(CancellationToken.None);

        Assert.True(item.State == ItemState.Done, $"{item.State} {item.Reason}\n{string.Join('\n', log.TakeLast(20))}");
        Assert.True(File.Exists(item.OutputPath));
        Assert.Matches(@"Ep «1»\.av1-VMAF\d+-P12\.mkv$", item.OutputPath);
        Assert.Empty(Directory.GetFiles(dir, "*.partial.mkv"));
        Assert.True(File.Exists(source));
    }
}
