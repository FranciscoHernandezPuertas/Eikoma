using System.Globalization;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Naming;

public static class OutputNaming
{
    /// <summary>Ruta final de la salida; nunca pisa un archivo existente (añade " (2)", " (3)"…).</summary>
    public static string FinalPath(QueueItem item, AppSettings s, double achievedVmaf, Func<string, bool> exists)
    {
        var hw = item.Encoder is not null;
        var name = (hw ? s.OutputTemplateGpu : s.OutputTemplate)
            .Replace("{name}", Path.GetFileNameWithoutExtension(item.SourcePath))
            .Replace("{codec}", item.Encoder?.StartsWith("hevc", StringComparison.Ordinal) == true ? "hevc" : "av1")
            .Replace("{qp}", ((int)(item.FoundCrf ?? 0)).ToString(CultureInfo.InvariantCulture))
            .Replace("{vmaf}", ((int)Math.Floor(achievedVmaf)).ToString(CultureInfo.InvariantCulture))
            .Replace("{preset}", item.Profile.Preset.ToString(CultureInfo.InvariantCulture));
        if (!name.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase)) name += ".mkv";

        var dir = OutputDirectory(item, s);
        var candidate = Path.Combine(dir, name);
        var stem = Path.GetFileNameWithoutExtension(name);
        for (var n = 2; exists(candidate); n++)
            candidate = Path.Combine(dir, $"{stem} ({n}).mkv");
        return candidate;
    }

    public static string PartialPathFor(string finalPath) =>
        Path.Combine(Path.GetDirectoryName(finalPath) ?? "", Path.GetFileNameWithoutExtension(finalPath) + ".partial.mkv");

    /// <summary>ab-av1 0.12 escribe en este archivo y lo renombra a la salida al terminar; un corte lo deja huérfano.</summary>
    public static string AbAv1TempFor(string outputPath) =>
        Path.Combine(Path.GetDirectoryName(outputPath) ?? "", ".tmp.ab-av1-encoding." + Path.GetFileName(outputPath));

    public static string OutputDirectory(QueueItem item, AppSettings s)
    {
        var sourceDir = Path.GetDirectoryName(Path.GetFullPath(item.SourcePath))!;
        if (s.Destination != OutputDestination.Mirror || string.IsNullOrWhiteSpace(s.MirrorRoot))
            return sourceDir;
        var relative = Path.GetRelativePath(Path.GetFullPath(item.ScanRoot), sourceDir);
        // Si la fuente no cuelga de ScanRoot no se inventa una ruta con "..": va a la raíz espejo.
        var dir = relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative)
            ? s.MirrorRoot
            : Path.GetFullPath(Path.Combine(s.MirrorRoot, relative));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
