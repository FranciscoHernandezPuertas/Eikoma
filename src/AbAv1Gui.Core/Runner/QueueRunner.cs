using AbAv1Gui.Core.Gpu;
using AbAv1Gui.Core.Naming;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Rules;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Core.Verify;

namespace AbAv1Gui.Core.Runner;

/// <summary>
/// Procesa la cola archivo a archivo: búsqueda (crf-search) → codificación a .partial.mkv →
/// verificación → nombre final. Guarda la cola en cada cambio de estado, así un cierre o un
/// apagado nunca pierde más que el archivo en curso.
/// </summary>
public sealed class QueueRunner(EncodeQueue queue, Func<AppSettings> settings, IToolRunner tools, IFileOps files, Action persist,
    Func<GpuCapabilities>? gpu = null)
{
    private const long MinCleanedBytes = 1024 * 1024;
    /// <summary>QP ya medidos por elemento: un reintento con VMAF−1 no vuelve a codificar muestras.</summary>
    private readonly Dictionary<Guid, Dictionary<int, QpScore>> _qpCache = new();

    private GpuCapabilities Caps => gpu?.Invoke() ?? GpuCapabilities.None;

    public event Action<QueueItem>? ItemChanged;
    public event Action<QueueItem, AbAv1Event>? Event;
    /// <summary>Línea de log del elemento: salida cruda de las herramientas o una clave "log.*|args" traducible.</summary>
    public event Action<QueueItem, string>? Log;
    /// <summary>Solo cuando ya no queda nada pendiente (no al pausar ni al detener).</summary>
    public event Action? QueueFinished;

    public bool PauseAfterCurrent { get; set; }
    public bool IsPaused { get; private set; }

    public void PauseNow() { tools.SuspendAll(); IsPaused = true; }
    public void ResumeNow() { tools.ResumeAll(); IsPaused = false; }

    /// <param name="estimateOnly">Solo busca el CRF/QP de los pendientes que no lo tienen (Estimar): se quedan en Pendiente
    /// con el tamaño y el tiempo previstos, y la conversión posterior ya no repite la búsqueda.</param>
    public async Task RunAsync(CancellationToken ct, bool estimateOnly = false)
    {
        IsPaused = false;
        while (!ct.IsCancellationRequested)
        {
            if ((estimateOnly ? queue.Items.FirstOrDefault(i => i.State == ItemState.Pending && i.FoundCrf is null && i.PredictedPercent is null) : queue.NextPending()) is not { } item)
            {
                QueueFinished?.Invoke();
                return;
            }

            var s = settings();
            string outDir;
            try
            {
                outDir = OutputNaming.OutputDirectory(item, s);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                Finish(item, ItemState.Failed, $"reason.exception|{e.Message}");
                continue;
            }
            if (!estimateOnly && FreeBytesOrNull(outDir) is { } free && free < item.SourceSize * 1.2)
            {
                Log?.Invoke(item, $"log.lowDisk|{outDir}");
                IsPaused = true;
                return;
            }

            await ProcessAsync(item, s, ct, estimateOnly);

            if (PauseAfterCurrent)
            {
                PauseAfterCurrent = false;
                IsPaused = true;
                return;
            }
        }
    }

    /// <summary>null si el SO no sabe decirlo (p. ej. ciertas rutas de red): entonces no se pausa por espacio.</summary>
    private long? FreeBytesOrNull(string dir)
    {
        try { return files.FreeBytes(dir); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    private async Task ProcessAsync(QueueItem item, AppSettings s, CancellationToken ct, bool estimateOnly = false)
    {
        if (!estimateOnly)
        {
            item.StartedAt ??= DateTimeOffset.Now;
            item.Attempts++;
        }
        // La GPU puede haber cambiado desde que se encoló (otro equipo, driver): nunca se cambia de modo en silencio.
        if (item.Profile.Mode != EncodeMode.Av1Cpu)
        {
            if (Caps.Pick(item.Profile.Mode) is not { } encoder)
            {
                Finish(item, ItemState.Failed, $"reason.gpuUnavailable.{item.Profile.Mode}");
                return;
            }
            // Un QP solo vale para el codificador con el que se midió (escalas y calidad distintas): se busca de nuevo.
            if (item.Encoder is not null && item.Encoder != encoder && item.FoundCrf is not null)
            {
                Log?.Invoke(item, $"log.encoderChanged|{item.Encoder}|{encoder}");
                item.FoundCrf = null;
                item.FoundVmaf = null;
                _qpCache.Remove(item.Id);
            }
            item.Encoder = encoder;
        }
        else item.Encoder = null;
        try
        {
            while (true)
            {
                if (item.FoundCrf is null)
                {
                    var search = await SearchAsync(item, s, ct);
                    switch (search.Action)
                    {
                        case RuleAction.RetryLowerVmaf:
                            item.TargetVmaf = search.NewTarget!.Value;
                            Log?.Invoke(item, $"log.lowerVmaf|{item.TargetVmaf}");
                            continue;
                        case RuleAction.CleanAndRetry:
                            if (await CleanAsync(item, ct)) continue;
                            Finish(item, ItemState.Failed, "reason.cleanFailed");
                            return;
                        case RuleAction.Encode:
                            item.FoundCrf = search.Crf;
                            item.FoundVmaf = search.Vmaf;
                            if (!estimateOnly) break;
                            // Un CRF medido sobre la copia limpia no sirve sin ella: la conversión buscará otra vez
                            // (la estimación queda en PredictedPercent). Así no se guarda una copia de tamaño completo.
                            if (item.CleanedInputPath is not null) item.FoundCrf = item.FoundVmaf = null;
                            DeleteTemps(item);
                            Set(item, ItemState.Pending);
                            return;
                        default:
                            Finish(item, search.Action switch
                            {
                                RuleAction.NotWorth => ItemState.NotWorth,
                                RuleAction.Skip => ItemState.Skipped,
                                _ => ItemState.Failed,
                            }, search.Reason);
                            return;
                    }
                }

                var encode = await EncodeAsync(item, s, ct);
                if (encode is null) break;
                if (encode.Action == RuleAction.CleanAndRetry && await CleanAsync(item, ct)) continue;
                Finish(item, ItemState.Failed, encode.Action == RuleAction.CleanAndRetry ? "reason.cleanFailed" : encode.Reason);
                return;
            }

            await VerifyAndFinishAsync(item, s, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Detenido: el archivo vuelve a Pendiente conservando el CRF; los temporales se borran.
            DeleteTemps(item);
            item.State = ItemState.Pending;
            Changed(item);
        }
        catch (Exception ex)
        {
            DeleteTemps(item);
            Finish(item, ItemState.Failed, $"reason.exception|{ex.Message}");
        }
    }

    private async Task<RuleDecision> SearchAsync(QueueItem item, AppSettings s, CancellationToken ct)
    {
        Set(item, ItemState.Searching);
        if (item.Encoder is not null) return await HwSearchAsync(item, s, ct);

        var samples = new List<SampleDone>();
        SearchDone? done = null;
        SearchError? error = null;
        async Task<ToolResult> Run(string? decoder)
        {
            samples.Clear();
            var args = CommandBuilder.CrfSearch(Input(item), item.Profile, item.TargetVmaf, s.TempDir ?? files.TempDir(), s.Threads, decoder);
            return await tools.RunAsync(Tool.AbAv1, args, line =>
            {
                Log?.Invoke(item, line);
                switch (AbAv1Parser.ParseStdout(line))
                {
                    case SampleDone sample: samples.Add(sample); Event?.Invoke(item, sample); break;
                    case SearchDone d: done = d; Event?.Invoke(item, d); break;
                    case SearchError e: error = e; Event?.Invoke(item, e); break;
                }
            }, line => Log?.Invoke(item, line), ct);
        }

        var decoder = Decoder(item);
        var result = await Run(decoder);
        // Sin ningún evento JSON, ab-av1 no llegó a buscar: si iba con GPU, se repite con CPU.
        if (decoder is not null && done is null && error is null && ShouldRetryOnCpu(item, result))
            result = await Run(null);

        if (done is null && error is null && result.ExitCode != 0)
            return RuleEngine.AfterFailure(result.ExitCode, result.StderrTail, item.CleanedInputPath is not null);
        if (samples.Count > 0) item.PredictedPercent = (done?.PredictedPercent) ?? samples[^1].PredictedPercent;
        item.PredictedSeconds = done?.PredictedSeconds;
        return RuleEngine.AfterSearch(new SearchResult(samples, done, error, result.ExitCode), item.TargetVmaf, item.Profile);
    }

    /// <summary>null = codificado; si no, la decisión ante el fallo.</summary>
    private async Task<RuleDecision?> EncodeAsync(QueueItem item, AppSettings s, CancellationToken ct)
    {
        var final = OutputNaming.FinalPath(item, s, item.FoundVmaf ?? item.TargetVmaf, files.Exists);
        item.PartialPath = OutputNaming.PartialPathFor(final);
        Set(item, ItemState.Encoding); // se guarda antes de lanzar: al reabrir se sabe qué parcial borrar

        Task<ToolResult> Run(string? decoder) => item.Encoder is { } encoder
            ? HwEncodeFullAsync(item, encoder, decoder, ct)
            : tools.RunAsync(Tool.AbAv1, CommandBuilder.Encode(Input(item), item.Profile, item.FoundCrf!.Value, item.PartialPath, s.Threads, decoder),
                line => Log?.Invoke(item, line), line =>
                {
                    Log?.Invoke(item, line);
                    if (AbAv1Parser.ParseStderr(line) is { } e) Event?.Invoke(item, e);
                }, ct);

        var decoder = Decoder(item);
        var result = await Run(decoder);
        if (decoder is not null && ShouldRetryOnCpu(item, result))
        {
            DeleteTemps(item, keepCleaned: true, keepPartialPath: true);
            result = await Run(null);
        }

        if (result.ExitCode == 0 && files.Exists(item.PartialPath)) return null;
        DeleteTemps(item, keepCleaned: true);
        return result.ExitCode == 0
            ? new RuleDecision(RuleAction.Fail, Reason: "reason.noOutput")
            : RuleEngine.AfterFailure(result.ExitCode, result.StderrTail, item.CleanedInputPath is not null);
    }

    /// <summary>Búsqueda propia para hardware: muestras de 20 s, cada QP codificado y medido con libvmaf.</summary>
    private async Task<RuleDecision> HwSearchAsync(QueueItem item, AppSettings s, CancellationToken ct)
    {
        var plan = SampleSet.Plan(MediaVerifier.Parse(await ProbeJsonAsync(Input(item), ct)).Duration);
        var dir = HwDir(item);
        files.EnsureDirectory(dir);
        var samplePaths = new List<string>();
        for (var i = 0; i < plan.Starts.Count; i++)
        {
            var path = Path.Combine(dir, $"s{i}.mkv");
            if (!files.Exists(path))
            {
                // Se extrae a otro nombre y se renombra al acabar: tras un corte nunca se reutiliza una muestra a medias.
                var extracting = Path.Combine(dir, $"s{i}.extract.mkv");
                var r = await tools.RunAsync(Tool.Ffmpeg, CommandBuilder.ExtractSample(Input(item), plan.Starts[i], plan.Duration, plan.WholeFile, extracting),
                    null, line => Log?.Invoke(item, line), ct);
                if (r.ExitCode != 0 || !files.Exists(extracting))
                    return RuleEngine.AfterFailure(r.ExitCode == 0 ? 1 : r.ExitCode, r.StderrTail, item.CleanedInputPath is not null);
                files.Move(extracting, path);
            }
            samplePaths.Add(path);
        }

        if (!_qpCache.TryGetValue(item.Id, out var cache)) _qpCache[item.Id] = cache = new();
        var (min, max) = HwEncoders.QpRange(item.Encoder!);
        var (samples, done, error) = await QpSearch.RunAsync(qp => EvaluateQpAsync(item, samplePaths, qp, ct), cache, min, max,
            item.TargetVmaf, item.Profile.MaxEncodedPercent, sample =>
            {
                Log?.Invoke(item, $"log.qpSample|{sample.Crf}|{sample.Vmaf:0.00}|{sample.PredictedPercent:0}");
                Event?.Invoke(item, sample);
            });
        if (done is not null) Event?.Invoke(item, done);
        if (samples.Count > 0) item.PredictedPercent = done?.PredictedPercent ?? samples[^1].PredictedPercent;
        return RuleEngine.AfterSearch(new SearchResult(samples, done, error, error is null ? 0 : 1), item.TargetVmaf, item.Profile);
    }

    private async Task<QpScore> EvaluateQpAsync(QueueItem item, IReadOnlyList<string> samplePaths, int qp, CancellationToken ct)
    {
        double vmafSum = 0, sourceBytes = 0, encodedBytes = 0;
        foreach (var sample in samplePaths)
        {
            var encoded = Path.Combine(Path.GetDirectoryName(sample)!, $"{Path.GetFileNameWithoutExtension(sample)}.q{qp}.mkv");
            Task<ToolResult> Encode(string? decoder) => tools.RunAsync(Tool.Ffmpeg,
                CommandBuilder.HwEncodeSample(sample, item.Encoder!, qp, encoded, decoder), null, line => Log?.Invoke(item, line), ct);
            var decoder = Decoder(item);
            var r = await Encode(decoder);
            if (decoder is not null && ShouldRetryOnCpu(item, r)) r = await Encode(null);
            if (r.ExitCode != 0 || !files.Exists(encoded))
                throw new InvalidOperationException(r.StderrTail.LastOrDefault(l => !string.IsNullOrWhiteSpace(l)) ?? $"ffmpeg {r.ExitCode}");

            double? vmaf = null;
            var v = await tools.RunAsync(Tool.Ffmpeg, CommandBuilder.Vmaf(encoded, sample, Environment.ProcessorCount), null,
                line => vmaf = FfmpegParsers.VmafScore(line) ?? vmaf, ct);
            vmaf ??= v.StderrTail.Select(FfmpegParsers.VmafScore).LastOrDefault(x => x is not null);
            if (vmaf is null) throw new InvalidOperationException($"libvmaf {v.ExitCode}: {v.StderrTail.LastOrDefault()}");

            vmafSum += vmaf.Value;
            sourceBytes += files.Size(sample);
            encodedBytes += files.Size(encoded);
            files.Delete(encoded);
        }
        return new QpScore(vmafSum / samplePaths.Count, sourceBytes > 0 ? encodedBytes / sourceBytes * 100 : 0);
    }

    private async Task<ToolResult> HwEncodeFullAsync(QueueItem item, string encoder, string? decoder, CancellationToken ct)
    {
        var progress = new FfmpegParsers.Progress(MediaVerifier.Parse(await ProbeJsonAsync(Input(item), ct)).Duration);
        return await tools.RunAsync(Tool.Ffmpeg,
            CommandBuilder.HwEncodeFull(Input(item), item.Profile, encoder, (int)item.FoundCrf!.Value, item.PartialPath!, decoder),
            line => { if (progress.Feed(line) is { } e) Event?.Invoke(item, e); },
            line => Log?.Invoke(item, line), ct);
    }

    private string? Decoder(QueueItem item) =>
        item.Profile.Decode == DecodeMode.Gpu && !item.GpuDecodeFailed ? Caps.Decoder : null;

    /// <summary>Falló con decodificación por GPU por algo que no son los metadatos: se marca y se sigue con CPU.</summary>
    private bool ShouldRetryOnCpu(QueueItem item, ToolResult result)
    {
        if (result.ExitCode == 0 || result.StderrTail.Any(AbAv1Parser.IsMetadataError)) return false;
        item.GpuDecodeFailed = true;
        Log?.Invoke(item, "log.gpuDecodeFallback");
        Changed(item);
        return true;
    }

    private string HwDir(QueueItem item) => Path.Combine(settings().TempDir ?? files.TempDir(), $"hw-{item.Id:N}");

    private async Task VerifyAndFinishAsync(QueueItem item, AppSettings s, CancellationToken ct)
    {
        Set(item, ItemState.Verifying);
        var partial = item.PartialPath!;
        string? problem;
        try
        {
            var source = MediaVerifier.Parse(await ProbeJsonAsync(item.SourcePath, ct));
            var output = MediaVerifier.Parse(await ProbeJsonAsync(partial, ct));
            problem = MediaVerifier.Check(source, output);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            problem = $"reason.verifyProbe|{ex.Message}";
        }

        if (problem is not null)
        {
            DeleteTemps(item);
            Finish(item, ItemState.Failed, problem);
            return;
        }

        // El nombre se recalcula por si otro archivo ocupó el destino mientras se codificaba;
        // si aun así el renombrado choca con algo, se reintenta una vez con un nombre nuevo.
        string? final = null;
        string? moveError = null;
        for (var attempt = 0; attempt < 2 && final is null; attempt++)
        {
            var candidate = OutputNaming.FinalPath(item, s, item.FoundVmaf ?? item.TargetVmaf, p => p != partial && files.Exists(p));
            try
            {
                files.Move(partial, candidate);
                final = candidate;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                moveError = e.Message;
            }
        }
        item.PartialPath = null; // desde aquí nada debe borrar la salida verificada
        if (final is null)
        {
            Finish(item, ItemState.Failed, $"reason.moveFailed|{partial}|{moveError}");
            return;
        }

        item.OutputPath = final;
        item.OutputSize = files.Size(final);
        DeleteTemps(item);
        Finish(item, ItemState.Done, null); // guardado antes de tocar el original

        if (!s.TrashOriginals) return;
        if (item.OutputSize >= item.SourceSize)
        {
            Log?.Invoke(item, "log.keptBigger");
            return;
        }
        try { files.Trash(item.SourcePath); }
        catch (Exception ex) { Log?.Invoke(item, $"log.trashFailed|{ex.Message}"); }
    }

    private async Task<string> ProbeJsonAsync(string path, CancellationToken ct)
    {
        var result = await tools.RunAsync(Tool.Ffprobe, CommandBuilder.Probe(path), null, null, ct);
        if (result.ExitCode != 0) throw new InvalidOperationException(result.StderrTail.LastOrDefault() ?? $"ffprobe {result.ExitCode}");
        return string.Join('\n', result.Stdout);
    }

    /// <summary>Copia sin adjuntos en la carpeta temporal (los 3 métodos del script). true si alguno funcionó.</summary>
    private async Task<bool> CleanAsync(QueueItem item, CancellationToken ct)
    {
        Log?.Invoke(item, "log.cleaning");
        var s = settings();
        // El Id va en el nombre: dos "Episode 01.mkv" de carpetas distintas nunca comparten copia.
        var cleaned = Path.Combine(s.TempDir ?? files.TempDir(),
            $"{Path.GetFileNameWithoutExtension(item.SourcePath)}.{item.Id:N}.clean{Path.GetExtension(item.SourcePath)}");
        string format;
        try { format = MediaVerifier.Parse(await ProbeJsonAsync(item.SourcePath, ct)).FormatName.Split(',')[0]; }
        catch (Exception ex) when (ex is not OperationCanceledException) { format = "matroska"; }

        item.CleanedInputPath = cleaned;
        Changed(item);
        foreach (var attempt in CommandBuilder.CleanupAttempts(item.SourcePath, cleaned, format))
        {
            var result = await tools.RunAsync(Tool.Ffmpeg, attempt, null, line => Log?.Invoke(item, line), ct);
            if (result.ExitCode == 0 && files.Exists(cleaned) && files.Size(cleaned) > MinCleanedBytes)
            {
                item.FoundCrf = null;
                item.FoundVmaf = null;
                return true;
            }
        }
        if (files.Exists(cleaned)) files.Delete(cleaned);
        item.CleanedInputPath = null;
        return false;
    }

    private static string Input(QueueItem item) => item.CleanedInputPath ?? item.SourcePath;

    private void DeleteTemps(QueueItem item, bool keepCleaned = false, bool keepPartialPath = false)
    {
        if (item.PartialPath is { } partial)
            foreach (var path in new[] { partial, OutputNaming.AbAv1TempFor(partial) }.Where(files.Exists))
                files.Delete(path);
        if (!keepPartialPath) item.PartialPath = null;
        if (keepCleaned) return;
        try { files.DeleteDirectory(HwDir(item)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log?.Invoke(item, $"log.tempKept|{e.Message}"); }
        _qpCache.Remove(item.Id);
        if (item.CleanedInputPath is { } cleaned && files.Exists(cleaned)) files.Delete(cleaned);
        item.CleanedInputPath = null;
    }

    private void Finish(QueueItem item, ItemState state, string? reason)
    {
        // Un estado final no deja temporales (copias limpias de tamaño completo, parciales).
        if (state != ItemState.Done) DeleteTemps(item);
        item.Reason = reason;
        item.FinishedAt = DateTimeOffset.Now;
        Set(item, state);
    }

    private void Set(QueueItem item, ItemState state)
    {
        item.State = state;
        Changed(item);
    }

    private void Changed(QueueItem item)
    {
        persist();
        ItemChanged?.Invoke(item);
    }
}
