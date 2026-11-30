using System.Text.RegularExpressions;

namespace AbAv1Gui.Core.Naming;

public static partial class LibraryScanner
{
    public static readonly string[] VideoExtensions = [".mp4", ".mkv", ".avi", ".mov", ".webm"];

    // Salidas finales (actuales y del script antiguo); el grupo "base" es el nombre del original.
    [GeneratedRegex(@"^(?<base>.+?)(\.av1|\.av1-VMAF\d+-[PQ]\d+|\.hevc-VMAF\d+-Q\d+)( \(\d+\))?\.mkv$", RegexOptions.IgnoreCase)]
    private static partial Regex FinalOutput();

    [GeneratedRegex(@"(\.partial\.mkv|\.clean\.[^.]+)$", RegexOptions.IgnoreCase)]
    private static partial Regex TempOutput();

    public static bool IsGeneratedOutput(string fileName) =>
        FinalOutput().IsMatch(fileName) || TempOutput().IsMatch(fileName);

    public static IReadOnlyList<string> Scan(string folder, IReadOnlySet<string> doneSources)
    {
        // Sin carpetas ocultas ni de sistema ($RECYCLE.BIN, System Volume Information…) y sin
        // fallar en las que no se pueden leer: añadir la raíz de un disco es un caso normal.
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        };
        var recursive = new EnumerationOptions
        {
            IgnoreInaccessible = true, RecurseSubdirectories = true, AttributesToSkip = options.AttributesToSkip,
        };
        var result = new List<string>();
        foreach (var dir in Directory.EnumerateDirectories(folder, "*", recursive).Prepend(folder))
        {
            var files = Directory.EnumerateFiles(dir, "*", options).Select(Path.GetFileName).OfType<string>().ToList();
            var doneBases = files.Select(f => FinalOutput().Match(f)).Where(m => m.Success && !TempOutput().IsMatch(m.Value))
                .Select(m => m.Groups["base"].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
            result.AddRange(files
                .Where(f => VideoExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .Where(f => !IsGeneratedOutput(f) && !doneBases.Contains(Path.GetFileNameWithoutExtension(f)))
                .Select(f => Path.Combine(dir, f))
                .Where(p => !doneSources.Contains(p)));
        }
        result.Sort(NaturalCompare);
        return result;
    }

    /// <summary>Orden natural: "E2" antes que "E10".</summary>
    public static int NaturalCompare(string? a, string? b)
    {
        if (a is null || b is null) return string.Compare(a, b, StringComparison.Ordinal);
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
            {
                int si = i, sj = j;
                while (i < a.Length && char.IsDigit(a[i])) i++;
                while (j < b.Length && char.IsDigit(b[j])) j++;
                var na = a[si..i].TrimStart('0');
                var nb = b[sj..j].TrimStart('0');
                var cmp = na.Length != nb.Length ? na.Length.CompareTo(nb.Length) : string.CompareOrdinal(na, nb);
                if (cmp != 0) return cmp;
            }
            else
            {
                var cmp = char.ToUpperInvariant(a[i]).CompareTo(char.ToUpperInvariant(b[j]));
                if (cmp != 0) return cmp;
                i++; j++;
            }
        }
        return (a.Length - i).CompareTo(b.Length - j);
    }
}
