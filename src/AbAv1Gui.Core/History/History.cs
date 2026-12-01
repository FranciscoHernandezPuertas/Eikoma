using System.Text.RegularExpressions;

namespace AbAv1Gui.Core.History;

/// <summary>Un archivo convertido (history.json; nunca se borra al limpiar la cola).</summary>
public sealed record HistoryEntry(DateTimeOffset Date, string Source, string Series, long SourceSize, long OutputSize);

public sealed record SeriesTotal(string Series, int Files, long SourceBytes, long SavedBytes);

public static partial class HistoryStats
{
    /// <summary>Nombre de la serie: la carpeta del archivo, o la de encima si es "Season 2", "Temporada 1", "S03"…</summary>
    public static string SeriesOf(string path)
    {
        var dir = Path.GetDirectoryName(path);
        var name = Path.GetFileName(dir);
        if (name is not null && SeasonFolder().IsMatch(name) && Path.GetFileName(Path.GetDirectoryName(dir)) is { Length: > 0 } parent)
            return parent;
        return string.IsNullOrEmpty(name) ? path : name;
    }

    public static IReadOnlyList<SeriesTotal> BySeries(IEnumerable<HistoryEntry> entries) =>
        entries.GroupBy(e => e.Series, StringComparer.OrdinalIgnoreCase)
            .Select(g => new SeriesTotal(g.First().Series, g.Count(), g.Sum(e => e.SourceSize), g.Sum(e => Math.Max(0, e.SourceSize - e.OutputSize))))
            .OrderByDescending(t => t.SavedBytes)
            .ToList();

    [GeneratedRegex(@"^(season|temporada|saison|staffel|series|s)[\s._-]*\d+$|^(specials|extras|especiales)$", RegexOptions.IgnoreCase)]
    private static partial Regex SeasonFolder();
}
