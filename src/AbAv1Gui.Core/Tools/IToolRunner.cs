namespace AbAv1Gui.Core.Tools;

public enum Tool { AbAv1, Ffmpeg, Ffprobe }

/// <summary>StderrTail = últimas 50 líneas de stderr (para el motivo del fallo).</summary>
public sealed record ToolResult(int ExitCode, IReadOnlyList<string> Stdout, IReadOnlyList<string> StderrTail);

/// <summary>Ejecuta las herramientas externas. Al cancelar, mata el árbol de procesos y lanza OperationCanceledException.</summary>
public interface IToolRunner
{
    Task<ToolResult> RunAsync(Tool tool, IReadOnlyList<string> args, Action<string>? onStdout, Action<string>? onStderr,
        CancellationToken ct);

    void SuspendAll();
    void ResumeAll();
}

public interface IFileOps
{
    bool Exists(string path);
    long Size(string path);
    void Delete(string path);
    void Move(string from, string to);
    long FreeBytes(string directory);
    /// <summary>Envía a la papelera del SO. Nunca borra de forma definitiva; si no puede, lanza.</summary>
    void Trash(string path);
    void EnsureDirectory(string path);
    /// <summary>Borra una carpeta temporal propia con todo su contenido; si no existe, no hace nada.</summary>
    void DeleteDirectory(string path);
    string TempDir();
}
