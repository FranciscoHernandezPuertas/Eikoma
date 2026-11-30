using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Core.Gpu;

/// <summary>
/// Detección por prueba real: se codifica 1 fotograma con cada codificador usando los mismos ajustes de calidad
/// que la codificación de verdad, y se decodifica un clip con cada aceleración. El nombre de la tarjeta solo se
/// muestra; nunca decide nada. Cada prueba tiene un tiempo límite: un driver roto puede colgar la inicialización.
/// </summary>
public static class GpuProbe
{
    public static readonly TimeSpan DefaultProbeTimeout = TimeSpan.FromSeconds(15);

    public static IReadOnlyList<string> DecoderCandidates() =>
        OperatingSystem.IsWindows() ? ["d3d11va", "cuda"]
        : OperatingSystem.IsMacOS() ? ["videotoolbox"]
        : ["vaapi", "cuda"];

    /// <param name="sampleForDecode">Ruta donde se crea (y luego se borra) el clip H.264 de 1 s de la prueba.</param>
    public static async Task<GpuCapabilities> DetectAsync(IToolRunner tools, IReadOnlyList<string> adapterNames,
        string sampleForDecode, CancellationToken ct, TimeSpan? probeTimeout = null)
    {
        var timeout = probeTimeout ?? DefaultProbeTimeout;
        var encoders = new List<string>();
        foreach (var encoder in HwEncoders.Av1.Concat(HwEncoders.Hevc))
        {
            var (min, max) = HwEncoders.QpRange(encoder);
            if (await Works(tools, ["-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=black:s=256x256:d=0.1",
                    "-frames:v", "1", .. HwEncoders.QualityArgs(encoder, (min + max) / 2), "-f", "null", "-"], timeout, ct))
                encoders.Add(encoder);
        }

        string? decoder = null;
        try
        {
            if (await Works(tools, ["-hide_banner", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=size=320x240:rate=24",
                    "-t", "1", "-c:v", "libx264", sampleForDecode], timeout, ct))
            {
                foreach (var candidate in DecoderCandidates())
                {
                    // shortcut: solo prueba que el dispositivo se crea; ffmpeg puede caer en silencio a CPU con códecs no soportados.
                    if (!await Works(tools, ["-hide_banner", "-loglevel", "error", "-hwaccel", candidate, "-i", sampleForDecode,
                            "-frames:v", "2", "-f", "null", "-"], timeout, ct)) continue;
                    decoder = candidate;
                    break;
                }
            }
        }
        finally
        {
            try { File.Delete(sampleForDecode); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        return new GpuCapabilities(encoders, decoder, adapterNames);
    }

    private static async Task<bool> Works(IToolRunner tools, IReadOnlyList<string> args, TimeSpan timeout, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(timeout);
        try
        {
            return (await tools.RunAsync(Tool.Ffmpeg, args, null, null, limit.Token)).ExitCode == 0;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return false; // se colgó: no disponible
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return false;
        }
    }
}
