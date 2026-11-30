using System.Globalization;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Tools;

/// <summary>Argumentos (sin el ejecutable) para ab-av1, ffmpeg y ffprobe.</summary>
public static class CommandBuilder
{
    public static IReadOnlyList<string> CrfSearch(string input, EncodeProfile p, double targetVmaf, string tempDir, int? threads)
    {
        List<string> args = ["crf-search", "-i", input, "--preset", N(p.Preset), "--min-vmaf", N(targetVmaf),
            "--max-encoded-percent", N(p.MaxEncodedPercent), "--temp-dir", tempDir, "--stdout-format", "json"];
        AddSvt(args, p, threads);
        return args;
    }

    public static IReadOnlyList<string> Encode(string input, EncodeProfile p, double crf, string output, int? threads)
    {
        List<string> args = ["encode", "-i", input, "--crf", N(crf), "--preset", N(p.Preset), "-o", output];
        AddSvt(args, p, threads);
        if (p.Audio == AudioMode.Opus) args.AddRange(["--acodec", "libopus"]);
        if (p.DownmixStereo) args.Add("--downmix-to-stereo");
        return args;
    }

    /// <summary>Los tres intentos de quitar adjuntos del script original, de más suave a más agresivo.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> CleanupAttempts(string input, string output, string containerFormat) =>
    [
        ["-y", "-i", input, "-map", "0:v", "-c:v", "copy", "-map", "0:a?", "-c:a", "copy", "-map", "0:s?", "-c:s", "copy",
         "-map_chapters", "0", "-map_metadata:g", "0", output],
        ["-y", "-i", input, "-map", "0", "-map", "-0:t", "-c", "copy", "-f", containerFormat, output],
        ["-y", "-i", input, "-map", "0:v", "-c:v", "libx264", "-crf", "18", "-map", "0:a?", "-c:a", "copy",
         "-map", "0:s?", "-c:s", "copy", "-map_chapters", "0", output],
    ];

    public static IReadOnlyList<string> Probe(string input) =>
        ["-v", "error", "-print_format", "json", "-show_format", "-show_streams", input];

    private static void AddSvt(List<string> args, EncodeProfile p, int? threads)
    {
        if (p.FilmGrain > 0) args.AddRange(["--svt", $"film-grain={N(p.FilmGrain)}"]);
        if (threads is > 0) args.AddRange(["--svt", $"lp={N(threads.Value)}"]);
    }

    private static string N(double value) => value.ToString(CultureInfo.InvariantCulture);
}
