using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Queue;

public sealed class EncodeQueue
{
    public List<QueueItem> Items { get; set; } = new();

    public QueueItem Add(string sourcePath, string scanRoot, EncodeProfile profile, long size)
    {
        var full = Path.GetFullPath(sourcePath);
        var existing = Items.FirstOrDefault(i => string.Equals(Path.GetFullPath(i.SourcePath), full, PathComparison));
        if (existing is not null) return existing;
        var item = new QueueItem
        {
            SourcePath = sourcePath, ScanRoot = scanRoot, Profile = profile,
            TargetVmaf = profile.MinVmaf, SourceSize = size,
        };
        Items.Add(item);
        return item;
    }

    /// <summary>
    /// Tras un cierre o apagado: lo que estaba en curso vuelve a Pendiente conservando el CRF
    /// ya encontrado. Devuelve los temporales que hay que borrar.
    /// </summary>
    public IReadOnlyList<string> NormalizeOnStartup()
    {
        var toDelete = new List<string>();
        foreach (var item in Items.Where(i => i.State is ItemState.Searching or ItemState.Encoding or ItemState.Verifying))
        {
            item.State = ItemState.Pending;
            if (item.PartialPath is { } partial) toDelete.AddRange([partial, Naming.OutputNaming.AbAv1TempFor(partial)]);
            if (item.CleanedInputPath is { } cleaned) toDelete.Add(cleaned);
            item.PartialPath = null;
            item.CleanedInputPath = null;
        }
        return toDelete;
    }

    public QueueItem? NextPending() => Items.FirstOrDefault(i => i.State == ItemState.Pending);

    public bool HasUnfinished => Items.Any(i => !i.IsTerminal);

    public void RetryFailed()
    {
        foreach (var item in Items.Where(i => i.State == ItemState.Failed))
        {
            item.State = ItemState.Pending;
            item.Attempts = 0;
            item.Reason = null;
        }
    }

    public void Move(Guid id, int newIndex)
    {
        var index = Items.FindIndex(i => i.Id == id);
        if (index < 0) return;
        var item = Items[index];
        Items.RemoveAt(index);
        Items.Insert(Math.Clamp(newIndex, 0, Items.Count), item);
    }

    private static StringComparison PathComparison =>
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
