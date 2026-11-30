using System.Globalization;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Tests;

internal sealed class FakeFiles : IFileOps
{
    public readonly Dictionary<string, long> Files = new();
    public readonly List<string> Trashed = new();
    public long Free = long.MaxValue;
    public bool FreeBytesThrows;
    /// <summary>Renombrados finales (parcial → nombre final) que fallan antes de funcionar.</summary>
    public int FinalMoveFailures;
    public readonly HashSet<string> Locked = new();
    public Action<string>? OnTrash;

    public bool Exists(string path) => Files.ContainsKey(path);
    public long Size(string path) => Files[path];
    public void Delete(string path)
    {
        if (Locked.Contains(path)) throw new IOException($"en uso: {path}");
        Files.Remove(path);
    }
    public void Move(string from, string to)
    {
        if (from.Contains(".partial.") && !to.Contains(".partial.") && FinalMoveFailures > 0)
        {
            FinalMoveFailures--;
            throw new IOException("destino ocupado");
        }
        Files[to] = Files[from];
        Files.Remove(from);
    }
    public long FreeBytes(string directory) => FreeBytesThrows ? throw new ArgumentException("UNC") : Free;
    public void Trash(string path) { OnTrash?.Invoke(path); Trashed.Add(path); Files.Remove(path); }
    public void EnsureDirectory(string path) { }
    public string TempDir() => "TMP";
}

internal sealed class FakeTools(FakeFiles files) : IToolRunner
{
    public const long TwoMiB = 2 * 1024 * 1024;
    public readonly List<(Tool Tool, IReadOnlyList<string> Args)> Calls = new();

    /// <summary>Líneas de stdout de crf-search según el --min-vmaf pedido.</summary>
    public Func<double, string[]> CrfSearch = _ => AbAv1ParserTests.Fixture("crf-search-ok.jsonl");
    /// <summary>Resultados de encode en orden; vacío = éxito.</summary>
    public readonly Queue<(int Exit, string[] Stderr)> EncodeResults = new();
    public string SourceProbe = ProbeFixture();
    public string OutputProbe = ProbeFixture();
    public Func<CancellationToken, Task>? DuringEncode;
    /// <summary>Si se fija, ffmpeg solo devuelve este código (pruebas de detección de GPU).</summary>
    public Func<IReadOnlyList<string>, int>? FfmpegExit;
    public int Suspended;

    public static string ProbeFixture() => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ffprobe.json"));

    public IEnumerable<IReadOnlyList<string>> CallsOf(string first) =>
        Calls.Where(c => c.Args.Count > 0 && c.Args[0] == first).Select(c => c.Args);

    private static string After(IReadOnlyList<string> args, string flag) => args[args.ToList().IndexOf(flag) + 1];

    public async Task<ToolResult> RunAsync(Tool tool, IReadOnlyList<string> args, Action<string>? onStdout,
        Action<string>? onStderr, CancellationToken ct)
    {
        Calls.Add((tool, args));
        ct.ThrowIfCancellationRequested();
        switch (tool)
        {
            case Tool.AbAv1 when args[0] == "crf-search":
            {
                var lines = CrfSearch(double.Parse(After(args, "--min-vmaf"), CultureInfo.InvariantCulture));
                foreach (var l in lines) onStdout?.Invoke(l);
                return new ToolResult(lines.Any(l => l.Contains("crf-search-done")) ? 0 : 1, lines, []);
            }
            case Tool.AbAv1 when args[0] == "encode":
            {
                // Como ab-av1 0.12: escribe en ".tmp.ab-av1-encoding.<salida>" y renombra al terminar.
                var output = After(args, "-o");
                var temp = Path.Combine(Path.GetDirectoryName(output) ?? "", ".tmp.ab-av1-encoding." + Path.GetFileName(output));
                files.Files[temp] = TwoMiB;
                if (DuringEncode is not null) await DuringEncode(ct);
                ct.ThrowIfCancellationRequested();
                files.Move(temp, output);
                var (exit, stderr) = EncodeResults.Count > 0
                    ? EncodeResults.Dequeue()
                    : (0, AbAv1ParserTests.Fixture("encode-stderr.txt"));
                foreach (var l in stderr) onStderr?.Invoke(l);
                if (exit != 0) files.Files.Remove(output);
                return new ToolResult(exit, [], stderr);
            }
            case Tool.Ffprobe:
                return new ToolResult(0, [args[^1].Contains(".partial.") ? OutputProbe : SourceProbe], []);
            case Tool.Ffmpeg when FfmpegExit is not null:
                return new ToolResult(FfmpegExit(args), [], []);
            case Tool.Ffmpeg:
                files.Files[args[^1]] = TwoMiB;
                return new ToolResult(0, [], []);
        }
        throw new InvalidOperationException($"llamada inesperada: {tool} {string.Join(' ', args)}");
    }

    public void SuspendAll() => Suspended++;
    public void ResumeAll() => Suspended--;
}
