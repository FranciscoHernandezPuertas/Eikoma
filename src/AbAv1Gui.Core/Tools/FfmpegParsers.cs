using System.Globalization;
using System.Text.RegularExpressions;

namespace AbAv1Gui.Core.Tools;

public static partial class FfmpegParsers
{
    [GeneratedRegex(@"VMAF score: ([\d.]+)")]
    private static partial Regex Vmaf();

    public static double? VmafScore(string line) =>
        Vmaf().Match(line) is { Success: true } m ? double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : null;

    /// <summary>Lee la salida de <c>-progress pipe:1</c> (clave=valor) de una codificación de duración conocida.</summary>
    public sealed class Progress(TimeSpan total)
    {
        private double _outSeconds;
        private double _fps;
        private double _speed;

        public EncodeProgress? Feed(string line)
        {
            var eq = line.IndexOf('=');
            if (eq <= 0) return null;
            var key = line[..eq].Trim();
            var value = line[(eq + 1)..].Trim();
            switch (key)
            {
                case "out_time_us" when long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var us):
                    _outSeconds = us / 1_000_000.0;
                    break;
                case "fps" when double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var fps):
                    _fps = fps;
                    break;
                case "speed" when double.TryParse(value.TrimEnd('x'), NumberStyles.Float, CultureInfo.InvariantCulture, out var speed):
                    _speed = speed;
                    break;
                case "progress":
                    var percent = total.TotalSeconds > 0 ? (int)Math.Clamp(_outSeconds / total.TotalSeconds * 100, 0, 100) : 0;
                    var eta = _speed > 0 ? TimeSpan.FromSeconds(Math.Max(0, (total.TotalSeconds - _outSeconds) / _speed)) : (TimeSpan?)null;
                    return new EncodeProgress(percent, _fps, eta is { } e ? $"{(int)e.TotalMinutes}:{e.Seconds:00}" : "");
            }
            return null;
        }
    }
}
