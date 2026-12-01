namespace AbAv1Gui.Core.Tools;

public abstract record AbAv1Event;
public sealed record SampleDone(double Crf, double Vmaf, long PredictedSize, double PredictedPercent, bool FromCache) : AbAv1Event;
/// <summary>PredictedSeconds: tiempo de codificación previsto por ab-av1 (null en la búsqueda por hardware).</summary>
public sealed record SearchDone(double Crf, double Vmaf, long PredictedSize, double PredictedPercent, double? PredictedSeconds = null) : AbAv1Event;
public sealed record SearchError(string Message) : AbAv1Event;
public sealed record EncodeProgress(int Percent, double Fps, string Eta) : AbAv1Event;
public sealed record EncodeDone(double SizeMiB, int Percent) : AbAv1Event;
