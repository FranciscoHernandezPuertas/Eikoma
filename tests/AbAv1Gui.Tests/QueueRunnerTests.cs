using System.Globalization;
using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Runner;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

public class QueueRunnerTests
{
    private static readonly string Dir = Path.Combine(Path.GetTempPath(), "abav1-runner");
    private static readonly string Source = Path.Combine(Dir, "Ep 1.mkv");
    private static readonly string Final = Path.Combine(Dir, "Ep 1.av1-VMAF80-P8.mkv");
    private static readonly string Partial = Path.Combine(Dir, "Ep 1.av1-VMAF80-P8.partial.mkv");
    private const long SourceSize = 100 * 1024 * 1024;

    private sealed class Rig
    {
        public readonly EncodeQueue Queue = new();
        public readonly FakeFiles Files = new();
        public readonly FakeTools Tools;
        public readonly AppSettings Settings = new();
        public readonly List<ItemState> States = new();
        public readonly QueueRunner Runner;
        public int Persisted;
        public int Finished;
        public GpuCapabilities Caps = GpuCapabilities.None;

        public Rig(int items = 1)
        {
            Tools = new FakeTools(Files);
            for (var i = 0; i < items; i++)
            {
                var path = i == 0 ? Source : Path.Combine(Dir, $"Ep {i + 1}.mkv");
                Files.Files[path] = SourceSize;
                Queue.Add(path, Dir, Settings.Profile, SourceSize);
            }
            Runner = new QueueRunner(Queue, () => Settings, Tools, Files, () => Persisted++, () => Caps);
            Runner.ItemChanged += item => { if (item.SourcePath == Source) States.Add(item.State); };
            Runner.QueueFinished += () => Finished++;
        }

        public QueueItem Item => Queue.Items[0];
    }

    private static string[] Samples(double vmaf, double percent) =>
    [
        "{\"crf\":30.0,\"from_cache\":false,\"predicted_encode_percent\":" + percent.ToString(CultureInfo.InvariantCulture) +
        ",\"predicted_encode_seconds\":1.0,\"predicted_encode_size\":1000,\"type\":\"sample-encode-done\",\"vmaf\":" +
        vmaf.ToString(CultureInfo.InvariantCulture) + "}",
        "{\"message\":\"Failed to find a suitable crf\",\"type\":\"crf-search-error\"}",
    ];

    [Fact]
    public async Task HappyPath_SearchEncodeVerify_RenamesAndPersistsEachState()
    {
        var rig = new Rig();
        await rig.Runner.RunAsync(CancellationToken.None);

        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.Equal([ItemState.Searching, ItemState.Encoding, ItemState.Verifying, ItemState.Done], rig.States.Distinct());
        Assert.True(rig.Persisted >= 4);
        Assert.True(rig.Files.Exists(Final));
        Assert.False(rig.Files.Exists(Partial));
        Assert.Equal(Final, rig.Item.OutputPath);
        Assert.Equal(FakeTools.TwoMiB, rig.Item.OutputSize);
        Assert.Equal(49.75, rig.Item.FoundCrf);
        Assert.Equal(["encode", "-i", Source, "--crf", "49.75", "--preset", "8", "-o", Partial], rig.Tools.CallsOf("encode").Single());
        Assert.True(rig.Files.Exists(Source));
    }

    [Fact]
    public async Task ResumedItemWithCrf_SkipsSearch()
    {
        var rig = new Rig();
        rig.Item.FoundCrf = 28;
        rig.Item.FoundVmaf = 95.2;
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Empty(rig.Tools.CallsOf("crf-search"));
        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.EndsWith("Ep 1.av1-VMAF95-P8.mkv", rig.Item.OutputPath);
    }

    [Fact]
    public async Task VmafNotReached_RetriesDownToFloor_ThenSkips()
    {
        var rig = new Rig();
        rig.Tools.CrfSearch = _ => Samples(90, 30);
        await rig.Runner.RunAsync(CancellationToken.None);
        var targets = rig.Tools.CallsOf("crf-search").Select(a => a[a.ToList().IndexOf("--min-vmaf") + 1]);
        Assert.Equal(["95", "94", "93", "92"], targets);
        Assert.Equal(ItemState.Skipped, rig.Item.State);
        Assert.Equal("reason.vmafNotReached|92", rig.Item.Reason);
        Assert.Empty(rig.Tools.CallsOf("encode"));
    }

    [Fact]
    public async Task TooBig_NotWorth_KeepsOriginal()
    {
        var rig = new Rig();
        rig.Tools.CrfSearch = _ => Samples(96, 120);
        rig.Settings.TrashOriginals = true;
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.NotWorth, rig.Item.State);
        Assert.Single(rig.Tools.CallsOf("crf-search"));
        Assert.True(rig.Files.Exists(Source));
        Assert.Empty(rig.Files.Trashed);
    }

    [Fact]
    public async Task MetadataError_CleansAndRetries_ThenDone()
    {
        var rig = new Rig();
        rig.Tools.EncodeResults.Enqueue((1, ["Could not write header for output file #0"]));
        await rig.Runner.RunAsync(CancellationToken.None);

        Assert.Equal(ItemState.Done, rig.Item.State);
        var cleaned = rig.Tools.CallsOf("-y").First()[^1];
        Assert.Matches(@"^TMP[\\/]Ep 1\.[0-9a-f]{32}\.clean\.mkv$", cleaned);
        Assert.Equal(2, rig.Tools.CallsOf("crf-search").Count());
        Assert.Equal(cleaned, rig.Tools.CallsOf("encode").Last()[2]);
        Assert.False(rig.Files.Exists(cleaned));
        Assert.Null(rig.Item.CleanedInputPath);
    }

    [Fact]
    public async Task VerifyFails_DeletesPartial_MarksFailed()
    {
        var rig = new Rig();
        rig.Tools.OutputProbe = rig.Tools.SourceProbe.Replace("\"codec_type\": \"subtitle\"", "\"codec_type\": \"data\"");
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Failed, rig.Item.State);
        Assert.StartsWith("reason.verifyStreams", rig.Item.Reason);
        Assert.False(rig.Files.Exists(Partial));
        Assert.False(rig.Files.Exists(Final));
        Assert.True(rig.Files.Exists(Source));
    }

    [Fact]
    public async Task Trash_OnlyWhenEnabledAndVerified()
    {
        var off = new Rig();
        await off.Runner.RunAsync(CancellationToken.None);
        Assert.Empty(off.Files.Trashed);

        var on = new Rig();
        on.Settings.TrashOriginals = true;
        await on.Runner.RunAsync(CancellationToken.None);
        Assert.Equal([Source], on.Files.Trashed);
    }

    [Fact]
    public async Task PauseAfterCurrent_StopsBeforeNextItem()
    {
        var rig = new Rig(items: 3);
        rig.Runner.ItemChanged += i => { if (i.State == ItemState.Encoding) rig.Runner.PauseAfterCurrent = true; };
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal([ItemState.Done, ItemState.Pending, ItemState.Pending], rig.Queue.Items.Select(i => i.State));
        Assert.True(rig.Runner.IsPaused);
        Assert.False(rig.Runner.PauseAfterCurrent);
        Assert.Equal(0, rig.Finished);
    }

    [Fact]
    public async Task Cancel_DuringEncode_RevertsToPendingAndDeletesPartial()
    {
        var rig = new Rig();
        using var cts = new CancellationTokenSource();
        rig.Tools.DuringEncode = _ => { cts.Cancel(); return Task.CompletedTask; };
        await rig.Runner.RunAsync(cts.Token);
        Assert.Equal(ItemState.Pending, rig.Item.State);
        Assert.Equal(49.75, rig.Item.FoundCrf);
        Assert.Null(rig.Item.PartialPath);
        Assert.False(rig.Files.Exists(Partial));
        Assert.False(rig.Files.Exists(Path.Combine(Dir, ".tmp.ab-av1-encoding.Ep 1.av1-VMAF80-P8.partial.mkv")));
        Assert.Empty(rig.Files.Files.Keys.Where(k => k.Contains(".tmp.ab-av1-encoding.")));
        Assert.Equal(0, rig.Finished);
    }

    [Fact]
    public async Task LowDisk_PausesWithoutTouchingItem()
    {
        var rig = new Rig();
        rig.Files.Free = 110 * 1024 * 1024; // < 100 MiB × 1,2
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Pending, rig.Item.State);
        Assert.Empty(rig.Tools.Calls);
        Assert.True(rig.Runner.IsPaused);
        Assert.Equal(0, rig.Finished);
    }

    [Fact]
    public async Task QueueFinished_RaisedOnlyWhenNothingPending()
    {
        var rig = new Rig(items: 2);
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.All(rig.Queue.Items, i => Assert.Equal(ItemState.Done, i.State));
        Assert.Equal(1, rig.Finished);
    }

    [Fact]
    public void PauseNow_SuspendsTools()
    {
        var rig = new Rig();
        rig.Runner.PauseNow();
        Assert.True(rig.Runner.IsPaused);
        Assert.Equal(1, rig.Tools.Suspended);
        rig.Runner.ResumeNow();
        Assert.False(rig.Runner.IsPaused);
        Assert.Equal(0, rig.Tools.Suspended);
    }

    [Fact]
    public async Task FreeBytesThrows_StillProcesses()
    {
        var rig = new Rig();
        rig.Files.FreeBytesThrows = true;
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Done, rig.Item.State);
    }

    [Fact]
    public async Task SameNamedSources_GetDistinctCleanedCopies_DeletedWhenFailed()
    {
        var rig = new Rig();
        var other = Path.Combine(Dir, "S2", "Ep 1.mkv");
        rig.Files.Files[other] = SourceSize;
        rig.Queue.Add(other, Dir, rig.Settings.Profile, SourceSize);
        for (var i = 0; i < 4; i++) rig.Tools.EncodeResults.Enqueue((1, ["Could not write header for output file #0"]));

        await rig.Runner.RunAsync(CancellationToken.None);

        var cleanedPaths = rig.Tools.CallsOf("-y").Select(a => a[^1]).Distinct().ToList();
        Assert.Equal(2, cleanedPaths.Count);
        Assert.All(rig.Queue.Items, i => Assert.Equal(ItemState.Failed, i.State));
        Assert.Empty(rig.Files.Files.Keys.Where(k => k.Contains(".clean.")));
    }

    [Fact]
    public async Task FinalMoveFails_KeepsVerifiedOutputOnDisk()
    {
        var rig = new Rig();
        rig.Files.FinalMoveFailures = 2;
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Failed, rig.Item.State);
        Assert.StartsWith("reason.moveFailed", rig.Item.Reason);
        Assert.True(rig.Files.Exists(Partial));
    }

    [Fact]
    public async Task FinalMoveFailsOnce_RetriesWithFreshName()
    {
        var rig = new Rig();
        rig.Files.FinalMoveFailures = 1;
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.True(rig.Files.Exists(rig.Item.OutputPath!));
    }

    [Fact]
    public async Task Done_IsPersistedBeforeTrash()
    {
        var rig = new Rig();
        rig.Settings.TrashOriginals = true;
        ItemState? stateAtTrash = null;
        var persistedAtTrash = 0;
        rig.Files.OnTrash = _ => { stateAtTrash = rig.Item.State; persistedAtTrash = rig.Persisted; };
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Done, stateAtTrash);
        Assert.Equal(rig.Persisted, persistedAtTrash);
    }

    [Fact]
    public async Task OutputBiggerThanSource_KeepsOriginal()
    {
        var rig = new Rig();
        rig.Settings.TrashOriginals = true;
        rig.Item.SourceSize = FakeTools.TwoMiB - 1;
        await rig.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.Empty(rig.Files.Trashed);
    }

    [Fact]
    public void TryDeleteAll_SkipsLockedFiles_AndReportsThem()
    {
        var files = new FakeFiles();
        files.Files["a"] = 1;
        files.Files["b"] = 1;
        files.Locked.Add("a");
        Assert.Equal(["a"], TempCleaner.TryDeleteAll(files, ["a", "b", "missing"]));
        Assert.False(files.Exists("b"));
    }

    [Fact]
    public async Task HevcGpu_SearchesQpWithSamples_EncodesWithFfmpeg_Done()
    {
        var rig = new Rig();
        rig.Caps = new GpuCapabilities(["hevc_amf"], null, []);
        rig.Item.Profile = rig.Item.Profile with { Mode = EncodeMode.HevcGpu };

        await rig.Runner.RunAsync(CancellationToken.None);

        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.Equal("hevc_amf", rig.Item.Encoder);
        Assert.Equal(10, rig.Item.FoundCrf);
        Assert.Equal(Path.Combine(Dir, "Ep 1.hevc-VMAF95-Q10.mkv"), rig.Item.OutputPath);
        Assert.DoesNotContain(rig.Tools.Calls, c => c.Tool == Tool.AbAv1);
        Assert.Contains(rig.Tools.Calls, c => c.Tool == Tool.Ffmpeg && c.Args.Contains("-progress") && c.Args.Contains("hevc_amf"));
        // Una muestra a medias por un corte nunca se reutiliza: se extrae a otro nombre y se renombra al terminar.
        Assert.All(rig.Tools.Calls.Where(c => c.Args.Contains("-dn")), c => Assert.EndsWith(".extract.mkv", c.Args[^1]));
    }

    [Fact]
    public async Task GpuModeWithoutEncoder_FailsItemWithReason()
    {
        var rig = new Rig(items: 2);
        rig.Item.Profile = rig.Item.Profile with { Mode = EncodeMode.HevcGpu };

        await rig.Runner.RunAsync(CancellationToken.None);

        Assert.Equal(ItemState.Failed, rig.Item.State);
        Assert.Equal("reason.gpuUnavailable.HevcGpu", rig.Item.Reason);
        Assert.Equal(ItemState.Done, rig.Queue.Items[1].State);
    }

    [Fact]
    public async Task GpuDecodeFailure_RetriesOnCpuOnce()
    {
        var rig = new Rig();
        rig.Caps = new GpuCapabilities([], "d3d11va", []);
        rig.Item.Profile = rig.Item.Profile with { Decode = DecodeMode.Gpu };
        rig.Tools.FailAbAv1 = args => args.Contains("hwaccel=d3d11va");

        await rig.Runner.RunAsync(CancellationToken.None);

        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.True(rig.Item.GpuDecodeFailed);
        Assert.Single(rig.Tools.CallsOf("crf-search"), a => a.Contains("hwaccel=d3d11va"));
        Assert.DoesNotContain("hwaccel=d3d11va", rig.Tools.CallsOf("encode").Single());
    }

    [Fact]
    public async Task HwTemps_DeletedOnStopAndFinish()
    {
        var done = new Rig();
        done.Caps = new GpuCapabilities(["hevc_amf"], null, []);
        done.Item.Profile = done.Item.Profile with { Mode = EncodeMode.HevcGpu };
        await done.Runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Done, done.Item.State);
        Assert.DoesNotContain(done.Files.Files.Keys, k => k.Contains("hw-"));

        var stopped = new Rig();
        stopped.Caps = new GpuCapabilities(["hevc_amf"], null, []);
        stopped.Item.Profile = stopped.Item.Profile with { Mode = EncodeMode.HevcGpu };
        using var cts = new CancellationTokenSource();
        stopped.Tools.DuringEncode = _ => { cts.Cancel(); return Task.CompletedTask; };
        await stopped.Runner.RunAsync(cts.Token);
        Assert.Equal(ItemState.Pending, stopped.Item.State);
        Assert.DoesNotContain(stopped.Files.Files.Keys, k => k.Contains("hw-") || k.Contains(".partial."));
    }

    [Fact]
    public async Task ResumedWithDifferentEncoder_SearchesAgain()
    {
        var rig = new Rig();
        rig.Caps = new GpuCapabilities(["hevc_amf"], null, []);
        rig.Item.Profile = rig.Item.Profile with { Mode = EncodeMode.HevcGpu };
        rig.Item.Encoder = "hevc_nvenc";
        rig.Item.FoundCrf = 30;
        rig.Item.FoundVmaf = 95.5;

        await rig.Runner.RunAsync(CancellationToken.None);

        Assert.Equal(ItemState.Done, rig.Item.State);
        Assert.Equal("hevc_amf", rig.Item.Encoder);
        Assert.Equal(10, rig.Item.FoundCrf);
        Assert.Contains(rig.Tools.Calls, c => c.Args.Contains("-lavfi"));
    }
}
