using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Tests;

public class EncodeQueueTests
{
    [Fact]
    public void Add_UsesProfileVmaf_AndIgnoresDuplicates()
    {
        var q = new EncodeQueue();
        var item = q.Add("D:/S/a.mkv", "D:/S", new EncodeProfile(MinVmaf: 93), 100);
        q.Add("D:/S/a.mkv", "D:/S", new EncodeProfile(), 100);
        Assert.Single(q.Items);
        Assert.Equal(93, item.TargetVmaf);
        Assert.Equal(ItemState.Pending, item.State);
    }

    [Fact]
    public void NormalizeOnStartup_ResetsInFlight_KeepsCrf_ReturnsPartials()
    {
        var q = new EncodeQueue();
        var item = q.Add("a.mkv", ".", new EncodeProfile(), 1);
        item.State = ItemState.Encoding;
        item.FoundCrf = 28;
        item.PartialPath = "x.partial.mkv";
        item.CleanedInputPath = "a.clean.mkv";

        var toDelete = q.NormalizeOnStartup();

        Assert.Equal(["x.partial.mkv", ".tmp.ab-av1-encoding.x.partial.mkv", "a.clean.mkv"], toDelete);
        Assert.Equal(ItemState.Pending, item.State);
        Assert.Equal(28, item.FoundCrf);
        Assert.Null(item.PartialPath);
        Assert.Null(item.CleanedInputPath);
    }

    [Fact]
    public void NextPending_SkipsDoneAndFailed_InOrder()
    {
        var q = new EncodeQueue();
        q.Add("1", ".", new EncodeProfile(), 1).State = ItemState.Done;
        q.Add("2", ".", new EncodeProfile(), 1).State = ItemState.Failed;
        q.Add("3", ".", new EncodeProfile(), 1);
        q.Add("4", ".", new EncodeProfile(), 1);
        Assert.Equal("3", q.NextPending()!.SourcePath);
    }

    [Fact]
    public void HasUnfinished_FalseWhenAllTerminal()
    {
        var q = new EncodeQueue();
        var a = q.Add("1", ".", new EncodeProfile(), 1);
        Assert.True(q.HasUnfinished);
        a.State = ItemState.NotWorth;
        Assert.False(q.HasUnfinished);
    }

    [Fact]
    public void RetryFailed_ResetsOnlyFailed()
    {
        var q = new EncodeQueue();
        var failed = q.Add("1", ".", new EncodeProfile(), 1);
        failed.State = ItemState.Failed; failed.Attempts = 2; failed.Reason = "x";
        var skipped = q.Add("2", ".", new EncodeProfile(), 1);
        skipped.State = ItemState.Skipped;

        q.RetryFailed();

        Assert.Equal(ItemState.Pending, failed.State);
        Assert.Equal(0, failed.Attempts);
        Assert.Null(failed.Reason);
        Assert.Equal(ItemState.Skipped, skipped.State);
    }

    [Fact]
    public void Move_ReordersItems()
    {
        var q = new EncodeQueue();
        q.Add("1", ".", new EncodeProfile(), 1);
        var b = q.Add("2", ".", new EncodeProfile(), 1);
        q.Move(b.Id, 0);
        Assert.Equal("2", q.Items[0].SourcePath);
    }
}
