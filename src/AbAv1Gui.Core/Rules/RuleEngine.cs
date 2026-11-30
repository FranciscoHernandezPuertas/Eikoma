using System.Globalization;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Core.Rules;

public sealed record SearchResult(IReadOnlyList<SampleDone> Samples, SearchDone? Done, SearchError? Error, int ExitCode);

public enum RuleAction { Encode, RetryLowerVmaf, Skip, NotWorth, CleanAndRetry, Fail }

/// <summary>
/// Reason es una clave de traducción con argumentos separados por '|' (p. ej. "reason.notWorth|139"):
/// el Core no conoce el idioma de la interfaz.
/// </summary>
public sealed record RuleDecision(RuleAction Action, double? Crf = null, double? Vmaf = null, double? NewTarget = null, string? Reason = null);

/// <summary>Decisiones que sustituyen a los popups del script: nada espera a que alguien haga clic.</summary>
public static class RuleEngine
{
    public static RuleDecision AfterSearch(SearchResult r, double currentTarget, EncodeProfile p)
    {
        if (r.Done is { } done) return new RuleDecision(RuleAction.Encode, Crf: done.Crf, Vmaf: done.Vmaf);
        if (r.Error is null && r.ExitCode != 0) return AfterFailure(r.ExitCode, [], alreadyCleaned: true);

        // ab-av1 también "falla" cuando la calidad se alcanza pero el archivo no compensaría:
        // eso no se arregla bajando el VMAF.
        var reaching = r.Samples.Where(s => s.Vmaf >= currentTarget).ToList();
        if (reaching.Count > 0 && reaching.All(s => s.PredictedPercent > p.MaxEncodedPercent))
            return new RuleDecision(RuleAction.NotWorth, Reason: $"reason.notWorth|{Pct(reaching.Min(s => s.PredictedPercent))}");

        if (currentTarget - 1 >= p.MinVmaf - p.VmafFloorDelta)
            return new RuleDecision(RuleAction.RetryLowerVmaf, NewTarget: currentTarget - 1);

        if (p.OnFloorExhausted == FloorExhaustedAction.UseBest)
        {
            var best = r.Samples.Where(s => s.PredictedPercent <= p.MaxEncodedPercent).MaxBy(s => s.Vmaf);
            return best is null
                ? new RuleDecision(RuleAction.NotWorth, Reason: $"reason.notWorth|{Pct(r.Samples.Select(s => s.PredictedPercent).DefaultIfEmpty(0).Min())}")
                : new RuleDecision(RuleAction.Encode, Crf: best.Crf, Vmaf: best.Vmaf);
        }
        return new RuleDecision(RuleAction.Skip, Reason: $"reason.vmafNotReached|{currentTarget.ToString(CultureInfo.InvariantCulture)}");
    }

    public static RuleDecision AfterFailure(int exitCode, IReadOnlyList<string> stderrTail, bool alreadyCleaned)
    {
        if (!alreadyCleaned && stderrTail.Any(AbAv1Parser.IsMetadataError))
            return new RuleDecision(RuleAction.CleanAndRetry);
        var last = stderrTail.LastOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim() ?? "";
        return new RuleDecision(RuleAction.Fail, Reason: $"reason.exitCode|{exitCode}|{last}");
    }

    private static string Pct(double value) => ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
}
