namespace AbAv1Gui.Core.Tools;

public abstract record AbAv1Event;
public sealed record SampleDone(double Crf, double Vmaf, long PredictedSize, double PredictedPercent, bool FromCache) : AbAv1Event;
public sealed record SearchDone(double Crf, double Vmaf, long PredictedSize, double PredictedPercent) : AbAv1Event;
public sealed record SearchError(string Message) : AbAv1Event;
public sealed record EncodeProgress(int Percent, double Fps, string Eta) : AbAv1Event;
public sealed record EncodeDone(double SizeMiB, int Percent) : AbAv1Event;
