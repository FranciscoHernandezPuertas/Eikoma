using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Queue;

public enum ItemState { Pending, Searching, Encoding, Verifying, Done, Failed, Skipped, NotWorth }

public sealed class QueueItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string SourcePath { get; set; } = "";
    /// <summary>Carpeta que eligió el usuario (para replicar el árbol en el destino espejo).</summary>
    public string ScanRoot { get; set; } = "";
    public EncodeProfile Profile { get; set; } = new();
    public ItemState State { get; set; } = ItemState.Pending;
    /// <summary>VMAF objetivo efectivo: empieza en Profile.MinVmaf y las reglas pueden bajarlo.</summary>
    public double TargetVmaf { get; set; }
    public double? FoundCrf { get; set; }
    public double? FoundVmaf { get; set; }
    public double? PredictedPercent { get; set; }
    /// <summary>Tiempo de codificación previsto (Estimar); null si no se sabe.</summary>
    public double? PredictedSeconds { get; set; }
    public string? PartialPath { get; set; }
    public string? OutputPath { get; set; }
    public string? Reason { get; set; }
    public int Attempts { get; set; }
    public long SourceSize { get; set; }
    public long? OutputSize { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? CleanedInputPath { get; set; }
    /// <summary>Codificador por hardware usado (p. ej. "hevc_amf"); null en la ruta ab-av1/CPU.</summary>
    public string? Encoder { get; set; }
    /// <summary>La decodificación por GPU falló con este archivo: se sigue con CPU.</summary>
    public bool GpuDecodeFailed { get; set; }

    public bool IsTerminal => State is ItemState.Done or ItemState.Failed or ItemState.Skipped or ItemState.NotWorth;
}
