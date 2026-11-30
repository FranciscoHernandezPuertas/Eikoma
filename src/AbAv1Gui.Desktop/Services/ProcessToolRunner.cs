using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Lanza las herramientas con ArgumentList y UTF-8; pausa real del árbol de procesos.</summary>
public sealed partial class ProcessToolRunner(Func<AppSettings> settings) : IToolRunner
{
    private const int TailLines = 50;
    private readonly HashSet<Process> _running = new();
    private volatile bool _paused;

    public async Task<ToolResult> RunAsync(Tool tool, IReadOnlyList<string> args, Action<string>? onStdout,
        Action<string>? onStderr, CancellationToken ct)
    {
        var s = settings();
        var exe = BinaryLocator.Find(tool, s.ToolsDir)
            ?? throw new FileNotFoundException($"{BinaryLocator.FileName(tool)} no encontrado");
        var result = await RunOnceAsync(exe, args, onStdout, onStderr, s.Priority, ct);
        if (result.ExitCode == 0 || AsciiRetryInput(args, result) is not { } input) return result;

        // Recurso de emergencia: la ruta de entrada no se pudo abrir; se reintenta con un alias ASCII.
        var alias = Path.Combine(s.TempDir ?? new SystemFileOps().TempDir(), $"in-{Guid.NewGuid():N}{Path.GetExtension(input)}");
        try
        {
            if (!TryHardLink(input, alias)) File.Copy(input, alias);
            var retried = args.Select(a => a == input ? alias : a).ToList();
            return await RunOnceAsync(exe, retried, onStdout, onStderr, s.Priority, ct);
        }
        finally
        {
            if (File.Exists(alias)) File.Delete(alias);
        }
    }

    // La pausa también vale para los procesos que arranquen mientras dura (entre búsqueda y codificación).
    public void SuspendAll() { _paused = true; foreach (var p in Snapshot()) ProcessTree.Suspend(p.Id); }
    public void ResumeAll() { _paused = false; foreach (var p in Snapshot()) ProcessTree.Resume(p.Id); }

    private Process[] Snapshot() { lock (_running) return _running.ToArray(); }

    private static string? AsciiRetryInput(IReadOnlyList<string> args, ToolResult result)
    {
        var index = args.ToList().IndexOf("-i");
        if (index < 0 || index + 1 >= args.Count) return null;
        var input = args[index + 1];
        var name = Path.GetFileName(input);
        var pathError = result.StderrTail.Any(l =>
            (l.Contains("No such file or directory", StringComparison.OrdinalIgnoreCase) ||
             l.Contains("Invalid argument", StringComparison.OrdinalIgnoreCase)) && l.Contains(name, StringComparison.Ordinal));
        return pathError && File.Exists(input) && !name.All(char.IsAscii) ? input : null;
    }

    private async Task<ToolResult> RunOnceAsync(string exe, IReadOnlyList<string> args, Action<string>? onStdout,
        Action<string>? onStderr, ProcessPriority priority, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new InvalidOperationException($"no se pudo iniciar {exe}");
        try
        {
            p.PriorityClass = priority switch
            {
                ProcessPriority.Normal => ProcessPriorityClass.Normal,
                ProcessPriority.Idle => ProcessPriorityClass.Idle,
                _ => ProcessPriorityClass.BelowNormal,
            };
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Terminó antes de cambiar la prioridad o el SO no lo permite: no es motivo de fallo.
        }

        if (OperatingSystem.IsWindows()) KillOnCloseJob.Assign(p);
        lock (_running) _running.Add(p);
        if (_paused) ProcessTree.Suspend(p.Id);
        var stdout = new List<string>();
        var tail = new Queue<string>();
        var readOut = Pump(p.StandardOutput, line => { lock (stdout) stdout.Add(line); onStdout?.Invoke(line); });
        var readErr = Pump(p.StandardError, line =>
        {
            lock (tail) { tail.Enqueue(line); if (tail.Count > TailLines) tail.Dequeue(); }
            onStderr?.Invoke(line);
        });
        await using (ct.Register(() => { try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } }))
        {
            try
            {
                await p.WaitForExitAsync(CancellationToken.None);
                await Task.WhenAll(readOut, readErr);
            }
            finally
            {
                lock (_running) _running.Remove(p);
            }
        }
        ct.ThrowIfCancellationRequested();
        return new ToolResult(p.ExitCode, stdout, tail.ToList());
    }

    /// <summary>Línea a línea; '\r' también corta línea (las barras de progreso lo usan).</summary>
    private static async Task Pump(StreamReader reader, Action<string> onLine)
    {
        var buffer = new char[4096];
        var line = new StringBuilder();
        int read;
        while ((read = await reader.ReadAsync(buffer)) > 0)
        {
            for (var i = 0; i < read; i++)
            {
                if (buffer[i] is '\r' or '\n')
                {
                    if (line.Length > 0) { onLine(line.ToString()); line.Clear(); }
                }
                else line.Append(buffer[i]);
            }
        }
        if (line.Length > 0) onLine(line.ToString());
    }

    private static bool TryHardLink(string target, string link)
    {
        try
        {
            return OperatingSystem.IsWindows() ? CreateHardLinkW(link, target, 0) : HardLinkUnix(target, link) == 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateHardLinkW(string link, string target, nint security);

    [LibraryImport("libc", EntryPoint = "link", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int HardLinkUnix(string target, string link);
}
