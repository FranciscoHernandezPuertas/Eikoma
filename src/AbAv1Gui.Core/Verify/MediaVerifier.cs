using System.Globalization;
using System.Text.Json;

namespace AbAv1Gui.Core.Verify;

public sealed record MediaInfo(TimeSpan Duration, int Video, int Audio, int Subtitle, string FormatName);

/// <summary>Comprueba que la salida es completa antes de darle su nombre final (y antes de tocar el original).</summary>
public static class MediaVerifier
{
    public static MediaInfo Parse(string ffprobeJson)
    {
        using var doc = JsonDocument.Parse(ffprobeJson);
        var root = doc.RootElement;
        var format = root.GetProperty("format");
        var seconds = format.TryGetProperty("duration", out var d)
            ? double.Parse(d.GetString()!, CultureInfo.InvariantCulture) : 0;
        var types = root.TryGetProperty("streams", out var streams)
            ? streams.EnumerateArray().Select(s => s.TryGetProperty("codec_type", out var t) ? t.GetString() : null).ToList()
            : [];
        return new MediaInfo(TimeSpan.FromSeconds(seconds), types.Count(t => t == "video"), types.Count(t => t == "audio"),
            types.Count(t => t == "subtitle"), format.TryGetProperty("format_name", out var f) ? f.GetString() ?? "" : "");
    }

    /// <summary>null si la salida es válida; si no, una clave de motivo traducible ("clave|args").</summary>
    public static string? Check(MediaInfo source, MediaInfo output)
    {
        var diff = Math.Abs((source.Duration - output.Duration).TotalSeconds);
        if (diff > 1)
            return $"reason.verifyDuration|{source.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)}|{output.Duration.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture)}";
        if (output.Video < 1 || output.Audio != source.Audio || output.Subtitle != source.Subtitle)
            return $"reason.verifyStreams|{source.Video}/{source.Audio}/{source.Subtitle}|{output.Video}/{output.Audio}/{output.Subtitle}";
        return null;
    }
}
