using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Gpu;

/// <summary>Lo que la GPU de este equipo puede hacer de verdad (según GpuProbe), no lo que dice su nombre.</summary>
public sealed record GpuCapabilities(IReadOnlyList<string> Encoders, string? Decoder, IReadOnlyList<string> AdapterNames)
{
    public static readonly GpuCapabilities None = new([], null, []);

    /// <summary>Codificador a usar para el modo, por preferencia NVENC → AMF → QSV; null en Av1Cpu o si no hay.</summary>
    public string? Pick(EncodeMode mode) => mode switch
    {
        EncodeMode.Av1Gpu => HwEncoders.Av1.FirstOrDefault(Encoders.Contains),
        EncodeMode.HevcGpu => HwEncoders.Hevc.FirstOrDefault(Encoders.Contains),
        _ => null,
    };

    public bool Supports(EncodeMode mode) => mode == EncodeMode.Av1Cpu || Pick(mode) is not null;
}
