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
    /// <summary>Intensidad de los temas temáticos: "subtle" o "expressive".</summary>
    public string ThematicStyle { get; set; } = "subtle";
    /// <summary>Alcance de la fuente del temático en Expresivo: "none", "minimal" (titulares) o "full".</summary>
    public string ThematicFont { get; set; } = "minimal";
    /// <summary>Buscar actualizaciones al arrancar y una vez al día en GitHub Releases.</summary>
    public bool CheckUpdates { get; set; } = true;
    public DateTimeOffset? LastUpdateCheck { get; set; }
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

    /// <summary>Corrige valores desconocidos de un settings.json editado a mano o de otra versión.</summary>
    public void Normalize()
    {
        if (ThematicStyle is not ("subtle" or "expressive")) ThematicStyle = "subtle";
        if (ThematicFont is not ("none" or "minimal" or "full")) ThematicFont = "minimal";
        if (ThemeMode is not ("native" or "light" or "dark")) ThemeMode = "native";
        if (Language is not ("es" or "en")) Language = "es";
    }
}
