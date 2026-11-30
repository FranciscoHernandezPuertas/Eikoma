using System.Diagnostics;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Busca ab-av1, ffmpeg y ffprobe: carpeta de la app → carpeta configurada → PATH.</summary>
public static class BinaryLocator
{
    public static string FileName(Tool tool)
    {
        var name = tool switch { Tool.AbAv1 => "ab-av1", Tool.Ffmpeg => "ffmpeg", _ => "ffprobe" };
        return OperatingSystem.IsWindows() ? name + ".exe" : name;
    }

    public static string? Find(Tool tool, string? configuredDir, string appDir, string? pathEnv)
    {
        var name = FileName(tool);
        IEnumerable<string?> dirs = [appDir, configuredDir, .. (pathEnv ?? "").Split(Path.PathSeparator)];
        return dirs.Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => Path.Combine(d!.Trim().Trim('"'), name))
            .FirstOrDefault(File.Exists);
    }

    public static string? Find(Tool tool, string? configuredDir) =>
        Find(tool, configuredDir, AppContext.BaseDirectory, Environment.GetEnvironmentVariable("PATH"));

    /// <summary>Primera línea de la versión, o null si no arranca en 5 s.</summary>
    public static string? Version(string exePath)
    {
        try
        {
            var flag = Path.GetFileNameWithoutExtension(exePath).Equals("ab-av1", StringComparison.OrdinalIgnoreCase) ? "--version" : "-version";
            using var p = Process.Start(new ProcessStartInfo(exePath, flag)
            {
                RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true,
            })!;
            var line = p.StandardOutput.ReadLine();
            if (!p.WaitForExit(5000)) p.Kill(true);
            return line?.Trim();
        }
        catch (Exception)
        {
            return null;
        }
    }
}
