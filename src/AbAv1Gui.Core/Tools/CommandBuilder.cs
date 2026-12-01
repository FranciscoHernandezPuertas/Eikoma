using System.Globalization;
using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Tools;

/// <summary>Argumentos (sin el ejecutable) para ab-av1, ffmpeg y ffprobe.</summary>
public static class CommandBuilder
{
    public static IReadOnlyList<string> CrfSearch(string input, EncodeProfile p, double targetVmaf, string tempDir, int? threads,
        string? hwDecoder = null)
    {
        List<string> args = ["crf-search", "-i", input, "--preset", N(p.Preset), "--min-vmaf", N(targetVmaf),
            "--max-encoded-percent", N(p.MaxEncodedPercent), "--temp-dir", tempDir, "--stdout-format", "json"];
        AddSvt(args, p, threads);
        AddDecoder(args, hwDecoder);
        return args;
    }

    public static IReadOnlyList<string> Encode(string input, EncodeProfile p, double crf, string output, int? threads,
        string? hwDecoder = null)
    {
        List<string> args = ["encode", "-i", input, "--crf", N(crf), "--preset", N(p.Preset), "-o", output];
        AddSvt(args, p, threads);
        if (p.Audio == AudioMode.Opus) args.AddRange(["--acodec", "libopus"]);
        if (p.DownmixStereo) args.Add("--downmix-to-stereo");
        AddDecoder(args, hwDecoder);
        return args;
    }

    /// <summary>Muestra de vídeo sin recodificar (desde un fotograma clave). wholeFile: el archivo entero.</summary>
    public static IReadOnlyList<string> ExtractSample(string input, double start, double duration, bool wholeFile, string output) =>
        wholeFile
            ? ["-y", "-i", input, "-map", "0:v:0", "-c", "copy", "-an", "-sn", "-dn", output]
            : ["-y", "-ss", N(start), "-i", input, "-t", N(duration), "-map", "0:v:0", "-c", "copy", "-an", "-sn", "-dn", output];

    public static IReadOnlyList<string> HwEncodeSample(string sample, string encoder, int qp, string output, string? hwDecoder) =>
        [.. DecoderInput(hwDecoder, sample), "-map", "0:v:0", .. HwEncoders.QualityArgs(encoder, qp), output];

    /// <summary>VMAF de la muestra codificada contra la original, ambas en 10 bits y alineadas a 0.</summary>
    public static IReadOnlyList<string> Vmaf(string distorted, string reference, int threads) =>
        ["-hide_banner", "-i", distorted, "-i", reference, "-lavfi",
         $"[0:v]format=yuv420p10le,setpts=PTS-STARTPTS[d];[1:v]format=yuv420p10le,setpts=PTS-STARTPTS[r];[d][r]libvmaf=n_threads={N(threads)}",
         "-f", "null", "-"];

    /// <summary>Codificación completa por hardware: vídeo principal recodificado; audio, subtítulos, adjuntos y capítulos copiados.</summary>
    public static IReadOnlyList<string> HwEncodeFull(string input, EncodeProfile p, string encoder, int qp, string output, string? hwDecoder)
    {
        List<string> args = [.. DecoderInput(hwDecoder, input), "-map", "0:v:0", "-map", "0:a?", "-map", "0:s?", "-map", "0:t?",
            "-map_metadata", "0", "-map_chapters", "0", "-c", "copy", .. HwEncoders.QualityArgs(encoder, qp)];
        // -ac con -c copy se ignora en silencio: bajar a estéreo obliga a recodificar (como ab-av1, a Opus).
        if (p.Audio == AudioMode.Opus || p.DownmixStereo) args.AddRange(["-c:a", "libopus"]);
        if (p.DownmixStereo) args.AddRange(["-ac", "2"]);
        args.AddRange(["-progress", "pipe:1", "-nostats", output]);
        return args;
    }

    private static IEnumerable<string> DecoderInput(string? hwDecoder, string input) =>
        hwDecoder is null ? ["-y", "-i", input] : ["-y", "-hwaccel", hwDecoder, "-i", input];

    private static void AddDecoder(List<string> args, string? hwDecoder)
    {
        if (hwDecoder is not null) args.AddRange(["--enc-input", $"hwaccel={hwDecoder}"]);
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

    /// <summary>Un fotograma a PNG para el comparador (búsqueda rápida por -ss antes de -i).</summary>
    public static IReadOnlyList<string> Frame(string input, double seconds, string output) =>
        ["-y", "-v", "error", "-ss", N(seconds), "-i", input, "-map", "0:v:0", "-frames:v", "1", output];

    public static IReadOnlyList<string> Probe(string input) =>
        ["-v", "error", "-print_format", "json", "-show_format", "-show_streams", input];

    private static void AddSvt(List<string> args, EncodeProfile p, int? threads)
    {
        if (p.FilmGrain > 0) args.AddRange(["--svt", $"film-grain={N(p.FilmGrain)}"]);
        if (threads is > 0) args.AddRange(["--svt", $"lp={N(threads.Value)}"]);
    }

    private static string N(double value) => value.ToString(CultureInfo.InvariantCulture);
}
