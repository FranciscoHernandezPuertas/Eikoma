using AbAv1Gui.Core.Automation;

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

    /// <summary>Convertir solo entre ScheduleStart y ScheduleEnd ("HH:mm"; pueden cruzar la medianoche).</summary>
    public bool ScheduleEnabled { get; set; }
    public string ScheduleStart { get; set; } = "01:00";
    public string ScheduleEnd { get; set; } = "08:00";
    /// <summary>Despertar el PC al empezar la franja (solo Windows, con la app abierta).</summary>
    public bool WakeToStart { get; set; }
    /// <summary>Pausa al usar el teclado o el ratón; reanuda tras IdleMinutes sin tocarlos.</summary>
    public bool PauseWhenActive { get; set; }
    public int IdleMinutes { get; set; } = 5;
    /// <summary>Tema ntfy (https://ntfy.sh/mi-tema o servidor propio): avisos al terminar la cola o si algo falla.</summary>
    public string? NotifyUrl { get; set; }
    /// <summary>Los vídeos nuevos de estas carpetas entran solos en la cola.</summary>
    public List<string> WatchedFolders { get; set; } = new();
    public List<FolderProfile> FolderProfiles { get; set; } = new();
    public bool MinimizeToTray { get; set; }
    public bool StartWithSystem { get; set; }
    /// <summary>Con ThemeMode "time": claro desde DayStart, oscuro desde NightStart.</summary>
    public string DayStart { get; set; } = "08:00";
    public string NightStart { get; set; } = "20:00";
    public bool FadeThemes { get; set; } = true;

    /// <summary>Corrige valores desconocidos de un settings.json editado a mano o de otra versión.</summary>
    public void Normalize()
    {
        if (ThematicStyle is not ("subtle" or "expressive")) ThematicStyle = "subtle";
        if (ThematicFont is not ("none" or "minimal" or "full")) ThematicFont = "minimal";
        if (ThemeMode is not ("native" or "light" or "dark" or "time")) ThemeMode = "native";
        if (Language is not ("es" or "en")) Language = "es";
        IdleMinutes = Math.Clamp(IdleMinutes, 1, 240);
        if (TimeWindow.Parse(ScheduleStart) is null) ScheduleStart = "01:00";
        if (TimeWindow.Parse(ScheduleEnd) is null) ScheduleEnd = "08:00";
        if (TimeWindow.Parse(DayStart) is null) DayStart = "08:00";
        if (TimeWindow.Parse(NightStart) is null) NightStart = "20:00";
        WatchedFolders ??= new();
        FolderProfiles ??= new();
    }
}
