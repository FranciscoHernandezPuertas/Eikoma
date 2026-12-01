using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AbAv1Gui.Core.Tools;

/// <summary>Lee la salida de ab-av1 0.12: JSON por stdout en crf-search, log humano por stderr en encode.</summary>
public static partial class AbAv1Parser
{
    [GeneratedRegex(@"(\d+)%, ([\d.]+) fps, eta (.+)$")]
    private static partial Regex Progress();

    [GeneratedRegex(@"^Encoded ([\d.]+) MiB \((\d+)%\)")]
    private static partial Regex Encoded();

    private static readonly string[] MetadataErrors =
        ["invalid default display window", "incorrect codec parameters", "-1094995529", "could not write header"];

    public static AbAv1Event? ParseStdout(string line)
    {
        if (string.IsNullOrWhiteSpace(line) || line[0] != '{') return null;
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (!root.TryGetProperty("type", out var type)) return null;
            return type.GetString() switch
            {
                "sample-encode-done" => new SampleDone(Num(root, "crf"), Num(root, "vmaf"), (long)Num(root, "predicted_encode_size"),
                    Num(root, "predicted_encode_percent"), root.TryGetProperty("from_cache", out var c) && c.GetBoolean()),
                "crf-search-done" => new SearchDone(Num(root, "crf"), Num(root, "vmaf"), (long)Num(root, "predicted_encode_size"),
                    Num(root, "predicted_encode_percent"),
                    root.TryGetProperty("predicted_encode_seconds", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetDouble() : null),
                "crf-search-error" => new SearchError(root.TryGetProperty("message", out var m) ? m.GetString() ?? "" : ""),
                _ => null,
            };
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return null;
        }
    }

    public static AbAv1Event? ParseStderr(string line)
    {
        if (Progress().Match(line) is { Success: true } p)
            return new EncodeProgress(int.Parse(p.Groups[1].Value, CultureInfo.InvariantCulture),
                double.Parse(p.Groups[2].Value, CultureInfo.InvariantCulture), p.Groups[3].Value.Trim());
        if (Encoded().Match(line.Trim()) is { Success: true } e)
            return new EncodeDone(double.Parse(e.Groups[1].Value, CultureInfo.InvariantCulture),
                int.Parse(e.Groups[2].Value, CultureInfo.InvariantCulture));
        return null;
    }

    public static bool IsMetadataError(string line) =>
        MetadataErrors.Any(m => line.Contains(m, StringComparison.OrdinalIgnoreCase));

    private static double Num(JsonElement root, string name) => root.GetProperty(name).GetDouble();
}
