using System.Diagnostics;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Nombres de las tarjetas gráficas, solo para mostrarlos (la capacidad la decide GpuProbe).</summary>
public static class GpuNames
{
    public static IReadOnlyList<string> Get()
    {
        try
        {
            if (OperatingSystem.IsWindows())
                return Lines("powershell", "-NoProfile", "-Command", "(Get-CimInstance Win32_VideoController).Name");
            if (OperatingSystem.IsMacOS())
                return Lines("system_profiler", "SPDisplaysDataType")
                    .Where(l => l.StartsWith("Chipset Model:", StringComparison.Ordinal))
                    .Select(l => l["Chipset Model:".Length..].Trim()).ToList();
            return Directory.GetDirectories("/sys/class/drm", "card*")
                .Select(d => Path.Combine(d, "device", "vendor")).Where(File.Exists)
                .Select(f => File.ReadAllText(f).Trim() switch
                {
                    "0x10de" => "NVIDIA", "0x1002" => "AMD", "0x8086" => "Intel", var v => v,
                })
                .Distinct().ToList();
        }
        catch (Exception)
        {
            return [];
        }
    }

    private static List<string> Lines(string exe, params string[] args)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, args)
        {
            RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true,
        })!;
        // Lectura asíncrona: con ReadToEnd la espera de 10 s nunca llegaría si PowerShell/WMI se cuelga.
        var output = p.StandardOutput.ReadToEndAsync();
        if (!p.WaitForExit(10_000))
        {
            p.Kill(true);
            return [];
        }
        return output.Result.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }
}
