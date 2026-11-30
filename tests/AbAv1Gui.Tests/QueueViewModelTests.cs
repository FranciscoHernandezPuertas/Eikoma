using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Desktop.ViewModels;

namespace AbAv1Gui.Tests;

public class QueueViewModelTests
{
    private sealed class Rig
    {
        public readonly EncodeQueue Queue = new();
        public readonly FakeFiles Files = new();
        public readonly AppSettings Settings = new();
        public readonly List<PostQueueAction> Executed = new();
        public int Delays;
        public Func<int, Task>? OnDelay;
        public readonly QueueViewModel Vm;

        public Rig()
        {
            Vm = new QueueViewModel(Queue, () => Settings, new FakeTools(Files), Files, () => { },
                a => Executed.Add(a),
                async _ => { Delays++; if (OnDelay is not null) await OnDelay(Delays); },
                action => action());
        }

        /// <summary>Un archivo que la cola procesará (la acción final solo corre si se terminó algo).</summary>
        public void AddPending(string name = "x.mkv")
        {
            var source = Path.Combine(Path.GetTempPath(), "abav1-vm", name);
            Files.Files[source] = 10;
            Queue.Add(source, Path.GetDirectoryName(source)!, new EncodeProfile(), 10);
        }
    }

    [Fact]
    public void AddFolder_UsesScannerAndSkipsQueuedDone()
    {
        var dir = Directory.CreateTempSubdirectory("abav1-vm-").FullName;
        foreach (var f in new[] { "a.mkv", "b.mkv", "b.av1-VMAF95-P8.mkv", "c.mkv" }) File.WriteAllBytes(Path.Combine(dir, f), [1]);
        var rig = new Rig();
        rig.Queue.Add(Path.Combine(dir, "c.mkv"), dir, new EncodeProfile(), 1).State = ItemState.Done;

        rig.Vm.AddFolder(dir);

        Assert.Equal([Path.Combine(dir, "c.mkv"), Path.Combine(dir, "a.mkv")], rig.Queue.Items.Select(i => i.SourcePath));
        Assert.Equal(dir, rig.Queue.Items[1].ScanRoot);
        Assert.Equal(2, rig.Vm.Items.Count);
        Assert.Equal(1, rig.Vm.TotalDone);
        Assert.Equal(2, rig.Vm.TotalCount);
    }

    [Fact]
    public async Task PostAction_CountsDownFrom60_AndCancelPreventsExecute()
    {
        var rig = new Rig();
        rig.AddPending();
        rig.Settings.PostAction = PostQueueAction.Shutdown;
        int? seen = null;
        rig.OnDelay = n =>
        {
            if (n == 3) { seen = rig.Vm.PostActionCountdown; rig.Vm.CancelPostAction(); }
            return Task.CompletedTask;
        };

        await rig.Vm.StartAsync();

        Assert.Equal(58, seen);
        Assert.Empty(rig.Executed);
        Assert.Null(rig.Vm.PostActionCountdown);
    }

    [Fact]
    public async Task PostAction_ExecutesAfter60Seconds()
    {
        var rig = new Rig();
        rig.AddPending();
        rig.Settings.PostAction = PostQueueAction.Sleep;
        await rig.Vm.StartAsync();
        Assert.Equal(60, rig.Delays);
        Assert.Equal([PostQueueAction.Sleep], rig.Executed);
    }

    [Fact]
    public async Task SampleEvents_FillChartPoints_AndRowsReflectState()
    {
        var rig = new Rig();
        var source = Path.Combine(Path.GetTempPath(), "abav1-vm", "x.mkv");
        rig.Files.Files[source] = 10;
        rig.Queue.Add(source, Path.GetDirectoryName(source)!, new EncodeProfile(), 10);
        rig.Vm.Refresh();

        await rig.Vm.StartAsync();

        Assert.Contains((49.75, 80.06), rig.Vm.ChartPoints.Select(p => (p.Crf, Math.Round(p.Vmaf, 2))));
        Assert.Equal(ItemState.Done, rig.Vm.Items.Single().State);
        Assert.Equal(1, rig.Vm.TotalDone);
        Assert.False(rig.Vm.IsRunning);
    }

    [Fact]
    public void AddFolder_SkipsOutputsOfDoneItems_WithCustomTemplate()
    {
        var dir = Directory.CreateTempSubdirectory("abav1-vm-").FullName;
        foreach (var f in new[] { "a.mkv", "a_av1.mkv" }) File.WriteAllBytes(Path.Combine(dir, f), [1]);
        var rig = new Rig();
        var done = rig.Queue.Add(Path.Combine(dir, "a.mkv"), dir, new EncodeProfile(), 1);
        done.State = ItemState.Done;
        done.OutputPath = Path.Combine(dir, "a_av1.mkv");

        rig.Vm.AddFolder(dir);

        Assert.Single(rig.Queue.Items);
    }

    [Fact]
    public async Task ResumedItemWithCrf_BecomesCurrent()
    {
        var rig = new Rig();
        var source = Path.Combine(Path.GetTempPath(), "abav1-vm", "resumed.mkv");
        rig.Files.Files[source] = 10;
        rig.Queue.Add(source, Path.GetDirectoryName(source)!, new EncodeProfile(), 10).FoundCrf = 30;
        string? nameWhileEncoding = null;
        rig.Vm.Runner.ItemChanged += i => { if (i.State == ItemState.Encoding) nameWhileEncoding = rig.Vm.CurrentName; };

        await rig.Vm.StartAsync();

        Assert.Equal("resumed.mkv", nameWhileEncoding);
    }

    [Fact]
    public async Task Start_WithNothingPending_DoesNotRunPostAction()
    {
        var rig = new Rig();
        rig.Settings.PostAction = PostQueueAction.Shutdown;
        await rig.Vm.StartAsync();
        Assert.Equal(0, rig.Delays);
        Assert.Empty(rig.Executed);
    }

    [Fact]
    public async Task Start_CpuOnlyQueue_DoesNotWaitForGpuDetection()
    {
        var never = new TaskCompletionSource();
        var files = new FakeFiles();
        var queue = new EncodeQueue();
        var source = Path.Combine(Path.GetTempPath(), "abav1-vm", "cpu.mkv");
        files.Files[source] = 10;
        queue.Add(source, Path.GetDirectoryName(source)!, new EncodeProfile(), 10);
        var vm = new QueueViewModel(queue, () => new AppSettings(), new FakeTools(files), files, () => { }, _ => { },
            _ => Task.CompletedTask, a => a(), ready: () => never.Task);

        await vm.StartAsync().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(ItemState.Done, queue.Items[0].State);
    }
}
