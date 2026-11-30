namespace AbAv1Gui.Core.Settings;

public enum FloorExhaustedAction { Skip, UseBest }
public enum AudioMode { Copy, Opus }
public enum OutputDestination { SameFolder, Mirror }
public enum ProcessPriority { Normal, BelowNormal, Idle }
public enum PostQueueAction { None, CloseApp, Sleep, Hibernate, Shutdown }
public enum EncodeMode { Av1Cpu, Av1Gpu, HevcGpu }
public enum DecodeMode { Cpu, Gpu }

/// <summary>Parámetros de codificación. Los valores por defecto son los de ab-av1 (VMAF 95, 80 %, preset 8).</summary>
public sealed record EncodeProfile(
    string Name = "Anime",
    int Preset = 8,
    double MinVmaf = 95,
    int MaxEncodedPercent = 80,
    double VmafFloorDelta = 3,
    FloorExhaustedAction OnFloorExhausted = FloorExhaustedAction.Skip,
    AudioMode Audio = AudioMode.Copy,
    bool DownmixStereo = false,
    int FilmGrain = 0,
    EncodeMode Mode = EncodeMode.Av1Cpu,
    DecodeMode Decode = DecodeMode.Cpu);

public sealed class AppSettings
{
    public string Language { get; set; } = "es";
    public string Theme { get; set; } = "system";
    public string ThemeMode { get; set; } = "native";
    public EncodeProfile Profile { get; set; } = new();
    public string OutputTemplate { get; set; } = "{name}.av1-VMAF{vmaf}-P{preset}.mkv";
    /// <summary>Salidas de codificadores por hardware: {codec} = av1 | hevc, {qp} = QP elegido.</summary>
    public string OutputTemplateGpu { get; set; } = "{name}.{codec}-VMAF{vmaf}-Q{qp}.mkv";
    public OutputDestination Destination { get; set; } = OutputDestination.SameFolder;
    public string? MirrorRoot { get; set; }
    public bool TrashOriginals { get; set; }
    public string? TempDir { get; set; }
    public ProcessPriority Priority { get; set; } = ProcessPriority.BelowNormal;
    public int? Threads { get; set; }
    public string? ToolsDir { get; set; }
    public PostQueueAction PostAction { get; set; } = PostQueueAction.None;
}
