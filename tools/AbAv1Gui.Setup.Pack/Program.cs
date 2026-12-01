using System.Security.Cryptography;
using AbAv1Gui.Setup.Engine;
using AbAv1Gui.Setup.Engine.Packaging;

// Uso:
//   pack   --host <AbAv1Gui-Setup.exe> --payload <carpeta publicada> --version <x.y.z> --rid <win-x64> --output <Setup.exe>
//   verify --input <Setup.exe> [--version <x.y.z>] [--rid <win-x64>]
// "pack" verifica siempre el resultado y escribe <output>.sha256; nada se publica si falla.
try
{
    if (args.Length == 0) return Usage();
    var options = Options(args.Skip(1).ToArray());
    switch (args[0])
    {
        case "pack":
        {
            var output = Path.GetFullPath(Required(options, "output"));
            var manifest = PackageWriter.Create(Required(options, "host"), Required(options, "payload"),
                Required(options, "version"), Required(options, "rid"), output, log: Console.WriteLine);
            Verify(output, manifest.Version, manifest.Rid);
            await using (var stream = File.OpenRead(output))
            {
                var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream));
                await File.WriteAllTextAsync(output + ".sha256", $"{hash}  {Path.GetFileName(output)}\n");
            }
            Console.WriteLine($"OK {Path.GetFileName(output)} ({new FileInfo(output).Length:N0} B)");
            return 0;
        }
        case "verify":
            Verify(Required(options, "input"), options.GetValueOrDefault("version"), options.GetValueOrDefault("rid"));
            return 0;
        default:
            return Usage();
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"ERROR: {ex.Message}");
    return ex is SetupException setup ? (int)setup.Code : 1;
}

static void Verify(string path, string? version, string? rid)
{
    var reader = PackageReader.TryOpen(path) ?? throw new SetupException(SetupExitCode.CorruptPackage, $"{path} no contiene un paquete.");
    if (version is not null && reader.Manifest.Version != version)
        throw new SetupException(SetupExitCode.CorruptPackage, $"Versión {reader.Manifest.Version}, se esperaba {version}.");
    if (rid is not null && reader.Manifest.Rid != rid)
        throw new SetupException(SetupExitCode.CorruptPackage, $"RID {reader.Manifest.Rid}, se esperaba {rid}.");
    reader.VerifyAll();
    Console.WriteLine($"Verificado: {reader.Manifest.Files.Count} ficheros, {reader.Manifest.TotalSize:N0} B, SHA-256 correctos.");
}

static Dictionary<string, string> Options(string[] args)
{
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    for (var i = 0; i < args.Length; i += 2)
    {
        if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length)
            throw new ArgumentException($"Argumento inválido: {args[i]}");
        result[args[i][2..]] = args[i + 1];
    }
    return result;
}

static string Required(Dictionary<string, string> options, string name) =>
    options.GetValueOrDefault(name) ?? throw new ArgumentException($"Falta --{name}.");

static int Usage()
{
    Console.Error.WriteLine("Uso: pack --host <exe> --payload <dir> --version <x.y.z> --rid <rid> --output <Setup.exe> | verify --input <Setup.exe> [--version v] [--rid r]");
    return 2;
}
