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
public sealed class QueueRunner(EncodeQueue queue, Func<AppSettings> settings, IToolRunner tools, IFileOps files, Action persist)
{
    private const long MinCleanedBytes = 1024 * 1024;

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

    public async Task RunAsync(CancellationToken ct)
    {
        IsPaused = false;
        while (!ct.IsCancellationRequested)
        {
            if (queue.NextPending() is not { } item)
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
            if (FreeBytesOrNull(outDir) is { } free && free < item.SourceSize * 1.2)
            {
                Log?.Invoke(item, $"log.lowDisk|{outDir}");
                IsPaused = true;
                return;
            }

            await ProcessAsync(item, s, ct);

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

    private async Task ProcessAsync(QueueItem item, AppSettings s, CancellationToken ct)
    {
        item.StartedAt ??= DateTimeOffset.Now;
        item.Attempts++;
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
                            break;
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
        var samples = new List<SampleDone>();
        SearchDone? done = null;
        SearchError? error = null;
        var args = CommandBuilder.CrfSearch(Input(item), item.Profile, item.TargetVmaf, s.TempDir ?? files.TempDir(), s.Threads);
        var result = await tools.RunAsync(Tool.AbAv1, args, line =>
        {
            Log?.Invoke(item, line);
            switch (AbAv1Parser.ParseStdout(line))
            {
                case SampleDone sample: samples.Add(sample); Event?.Invoke(item, sample); break;
                case SearchDone d: done = d; Event?.Invoke(item, d); break;
                case SearchError e: error = e; Event?.Invoke(item, e); break;
            }
        }, line => Log?.Invoke(item, line), ct);

        if (done is null && error is null && result.ExitCode != 0)
            return RuleEngine.AfterFailure(result.ExitCode, result.StderrTail, item.CleanedInputPath is not null);
        if (samples.Count > 0) item.PredictedPercent = (done?.PredictedPercent) ?? samples[^1].PredictedPercent;
        return RuleEngine.AfterSearch(new SearchResult(samples, done, error, result.ExitCode), item.TargetVmaf, item.Profile);
    }

    /// <summary>null = codificado; si no, la decisión ante el fallo.</summary>
    private async Task<RuleDecision?> EncodeAsync(QueueItem item, AppSettings s, CancellationToken ct)
    {
        var final = OutputNaming.FinalPath(item, s, item.FoundVmaf ?? item.TargetVmaf, files.Exists);
        item.PartialPath = OutputNaming.PartialPathFor(final);
        Set(item, ItemState.Encoding); // se guarda antes de lanzar: al reabrir se sabe qué parcial borrar

        var args = CommandBuilder.Encode(Input(item), item.Profile, item.FoundCrf!.Value, item.PartialPath, s.Threads);
        var result = await tools.RunAsync(Tool.AbAv1, args, line => Log?.Invoke(item, line), line =>
        {
            Log?.Invoke(item, line);
            if (AbAv1Parser.ParseStderr(line) is { } e) Event?.Invoke(item, e);
        }, ct);

        if (result.ExitCode == 0 && files.Exists(item.PartialPath)) return null;
        DeleteTemps(item, keepCleaned: true);
        return result.ExitCode == 0
            ? new RuleDecision(RuleAction.Fail, Reason: "reason.noOutput")
            : RuleEngine.AfterFailure(result.ExitCode, result.StderrTail, item.CleanedInputPath is not null);
    }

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

    private void DeleteTemps(QueueItem item, bool keepCleaned = false)
    {
        if (item.PartialPath is { } partial)
            foreach (var path in new[] { partial, OutputNaming.AbAv1TempFor(partial) }.Where(files.Exists))
                files.Delete(path);
        item.PartialPath = null;
        if (keepCleaned) return;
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
