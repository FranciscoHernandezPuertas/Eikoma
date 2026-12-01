using System.Text;

namespace AbAv1Gui.Setup.Engine;

/// <summary>Log de texto del instalador (una línea por evento, sin datos personales ni secretos).</summary>
public sealed class SetupLog : IDisposable
{
    private readonly object _gate = new();
    private readonly StreamWriter? _writer;

    public SetupLog(string? path)
    {
        Path = path;
        if (path is null) return;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))!);
            _writer = new StreamWriter(new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)) { AutoFlush = true };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Path = null; // sin log antes que sin instalador
        }
    }

    public string? Path { get; }

    public static string DefaultPath() =>
        System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"AB-AV1-GUI-Setup-{DateTime.Now:yyyyMMdd-HHmmss}-{Environment.ProcessId}.log");

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message) => Write("ERROR", message);

    private void Write(string level, string message)
    {
        lock (_gate)
            _writer?.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}");
    }

    public void Dispose()
    {
        lock (_gate) _writer?.Dispose();
    }
}
