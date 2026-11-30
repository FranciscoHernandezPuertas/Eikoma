using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Core.Gpu;

/// <summary>
/// Detección por prueba real: se codifica 1 fotograma con cada codificador y se decodifica un clip
/// con cada aceleración. El nombre de la tarjeta solo se muestra; nunca decide nada.
/// </summary>
public static class GpuProbe
{
    public static IReadOnlyList<string> DecoderCandidates() =>
        OperatingSystem.IsWindows() ? ["d3d11va", "cuda"]
        : OperatingSystem.IsMacOS() ? ["videotoolbox"]
        : ["vaapi", "cuda"];

    /// <param name="sampleForDecode">Ruta donde se crea (y luego se borra) el clip H.264 de 1 s de la prueba.</param>
    public static async Task<GpuCapabilities> DetectAsync(IToolRunner tools, IReadOnlyList<string> adapterNames,
        string sampleForDecode, CancellationToken ct)
    {
        var encoders = new List<string>();
        foreach (var encoder in HwEncoders.Av1.Concat(HwEncoders.Hevc))
        {
            if (await Works(tools, ["-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=black:s=256x256:d=0.1",
                    "-frames:v", "1", "-pix_fmt", "p010le", "-c:v", encoder, "-f", "null", "-"], ct))
                encoders.Add(encoder);
        }

        string? decoder = null;
        try
        {
            if (await Works(tools, ["-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=size=320x240:rate=24",
                    "-t", "1", "-c:v", "libx264", sampleForDecode], ct))
            {
                foreach (var candidate in DecoderCandidates())
                {
                    if (!await Works(tools, ["-hide_banner", "-loglevel", "error", "-hwaccel", candidate, "-i", sampleForDecode,
                            "-frames:v", "2", "-f", "null", "-"], ct)) continue;
                    decoder = candidate;
                    break;
                }
            }
        }
        finally
        {
            try { File.Delete(sampleForDecode); } catch (IOException) { }
        }
        return new GpuCapabilities(encoders, decoder, adapterNames);
    }

    private static async Task<bool> Works(IToolRunner tools, IReadOnlyList<string> args, CancellationToken ct)
    {
        try
        {
            return (await tools.RunAsync(Tool.Ffmpeg, args, null, null, ct)).ExitCode == 0;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return false;
        }
    }
}
