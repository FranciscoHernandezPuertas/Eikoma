using System.Globalization;

namespace AbAv1Gui.Core.Gpu;

/// <summary>
/// Codificadores por hardware y sus ajustes de máxima calidad, siempre en 10 bits.
/// AMF medido en una RX 6950 XT: sin -preanalysis (con p010le da "Invalid argument" y en 8 bits
/// bajó el VMAF a ~55 con el mismo tamaño); sin -vbaq (AMF lo desactiva con -rc cqp);
/// hevc_amf no admite -qp_b.
/// </summary>
public static class HwEncoders
{
    public static readonly string[] Av1 = ["av1_nvenc", "av1_amf", "av1_qsv"];
    public static readonly string[] Hevc = ["hevc_nvenc", "hevc_amf", "hevc_qsv"];

    public static (int Min, int Max) QpRange(string encoder) => encoder switch
    {
        // shortcut: rango ICQ de AV1 QSV sin verificar en hardware Intel; ajustar si Arc admite más.
        "av1_qsv" => (1, 51),
        _ when encoder.EndsWith("_qsv", StringComparison.Ordinal) => (1, 51),
        _ when encoder.StartsWith("av1", StringComparison.Ordinal) => (0, 255),
        _ => (0, 51),
    };

    public static IReadOnlyList<string> QualityArgs(string encoder, int qp)
    {
        var q = qp.ToString(CultureInfo.InvariantCulture);
        List<string> args = ["-c:v", encoder];
        if (encoder.EndsWith("_amf", StringComparison.Ordinal))
        {
            args.AddRange(["-usage", "transcoding", "-quality", "quality", "-rc", "cqp", "-qp_i", q, "-qp_p", q]);
            if (encoder.StartsWith("av1", StringComparison.Ordinal)) args.AddRange(["-qp_b", q]);
            args.AddRange(["-high_motion_quality_boost_enable", "1"]);
        }
        else if (encoder.EndsWith("_nvenc", StringComparison.Ordinal))
        {
            args.AddRange(["-preset", "p7", "-tune", "hq", "-multipass", "fullres", "-rc", "constqp", "-qp", q,
                "-spatial-aq", "1", "-temporal-aq", "1", "-bf", "4", "-b_ref_mode", "middle"]);
        }
        else
        {
            args.AddRange(["-preset", "veryslow", "-global_quality", q]);
        }
        args.AddRange(["-pix_fmt", "p010le"]);
        if (encoder.StartsWith("hevc", StringComparison.Ordinal)) args.AddRange(["-profile:v", "main10"]);
        return args;
    }
}
