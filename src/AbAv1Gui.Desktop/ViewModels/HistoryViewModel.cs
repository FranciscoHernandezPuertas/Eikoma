using System.Collections.ObjectModel;
using AbAv1Gui.Core.History;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AbAv1Gui.Desktop.ViewModels;

/// <summary>Barra de una serie: Ratio = ahorrado frente a la serie que más ahorró (0–1).</summary>
public sealed record SeriesRow(string Name, string Detail, double Ratio);

/// <summary>Página Historial: espacio ahorrado por serie con todo lo convertido (también lo ya quitado de la cola).</summary>
public sealed partial class HistoryViewModel : ObservableObject
{
    private readonly List<HistoryEntry> _entries;
    private readonly Action _save;

    public HistoryViewModel(List<HistoryEntry> entries, Action save)
    {
        _entries = entries;
        _save = save;
        Localizer.Instance.LanguageChanged += Refresh;
        Refresh();
    }

    public ObservableCollection<SeriesRow> Rows { get; } = new();
    [ObservableProperty] private string _totalText = "";

    /// <summary>Llamar con cada archivo que termina bien.</summary>
    public void Add(QueueItem item)
    {
        if (item is not { State: ItemState.Done, OutputSize: { } output }) return;
        _entries.Add(new HistoryEntry(DateTimeOffset.Now, item.SourcePath, HistoryStats.SeriesOf(item.SourcePath), item.SourceSize, output));
        _save();
        Refresh();
    }

    public void Refresh()
    {
        var l = Localizer.Instance;
        var series = HistoryStats.BySeries(_entries);
        var max = Math.Max(1, series.Count == 0 ? 1 : series[0].SavedBytes);
        Rows.Clear();
        foreach (var s in series)
            Rows.Add(new SeriesRow(s.Series, l.Translate(string.Join('|', "history.row", s.Files, QueueRowViewModel.Bytes(s.SavedBytes),
                Math.Round(100.0 * s.SavedBytes / Math.Max(1, s.SourceBytes)))), (double)s.SavedBytes / max));
        TotalText = l.Translate(string.Join('|', "history.total", QueueRowViewModel.Bytes(series.Sum(s => s.SavedBytes)), _entries.Count));
    }
}
