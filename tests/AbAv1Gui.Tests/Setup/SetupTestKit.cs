using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AbAv1Gui.Setup.Engine.Packaging;
using SetupProduct = AbAv1Gui.Setup.Engine.Product;

namespace AbAv1Gui.Tests.Setup;

/// <summary>Paquetes de prueba: un "ejecutable" con cabecera PE mínima y un payload pequeño.</summary>
internal static class SetupTestKit
{
    public const int PeOffset = 0x40;
    public const int SecurityEntry = PeOffset + 24 + 112 + 32;

    /// <summary>Cabecera MZ/PE32+ suficiente para que el lector encuentre la entrada de seguridad.</summary>
    public static string WriteHost(string directory)
    {
        var host = new byte[4096];
        host[0] = (byte)'M';
        host[1] = (byte)'Z';
        BinaryPrimitives.WriteInt32LittleEndian(host.AsSpan(0x3C), PeOffset);
        "PE\0\0"u8.CopyTo(host.AsSpan(PeOffset));
        BinaryPrimitives.WriteUInt16LittleEndian(host.AsSpan(PeOffset + 24), 0x20B);
        var path = Path.Combine(directory, "host.exe");
        File.WriteAllBytes(path, host);
        return path;
    }

    public static Dictionary<string, string> Payload(string version) => new()
    {
        [SetupProduct.ExeName] = $"ab-av1 gui exe {version}",
        ["AbAv1Gui.dll"] = $"assembly {version} " + new string('x', 5000),
        ["Assets/i18n/ja.json"] = "{\"hola\":\"こんにちは\"}",
        ["runtimes/win-x64/native/libSkiaSharp.dll"] = $"skia {version}",
        ["Archivo con espacios ñ.txt"] = "unicode",
        ["empty.bin"] = "",
    };

    public static string Build(string root, string version, Dictionary<string, string>? files = null)
    {
        var payload = Path.Combine(root, "payload-" + version);
        if (Directory.Exists(payload)) Directory.Delete(payload, true);
        foreach (var (relative, content) in files ?? Payload(version))
        {
            var full = Path.Combine(payload, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content, new UTF8Encoding(false));
        }
        var output = Path.Combine(root, $"Setup-{version}.exe");
        PackageWriter.Create(WriteHost(root), payload, version, "win-x64", output);
        return output;
    }

    /// <summary>Reescribe el manifest manteniendo coherente el hash del trailer (manipulación "inteligente").</summary>
    public static void RewriteManifest(string setup, Func<PackageManifest, PackageManifest> change)
    {
        var bytes = File.ReadAllBytes(setup);
        var trailer = bytes.AsSpan(bytes.Length - PackageFormat.TrailerSize);
        var hostLength = BinaryPrimitives.ReadInt64LittleEndian(trailer[16..]);
        var blobLength = BinaryPrimitives.ReadInt64LittleEndian(trailer[24..]);
        var manifestLength = BinaryPrimitives.ReadInt64LittleEndian(trailer[32..]);
        var manifest = JsonSerializer.Deserialize<PackageManifest>(
            bytes.AsSpan((int)(hostLength + blobLength), (int)manifestLength), Json)!;
        var newManifest = JsonSerializer.SerializeToUtf8Bytes(change(manifest), Json);

        using var output = new MemoryStream();
        output.Write(bytes, 0, (int)(hostLength + blobLength));
        output.Write(newManifest);
        var newTrailer = new byte[PackageFormat.TrailerSize];
        PackageFormat.Magic.CopyTo(newTrailer);
        trailer[8..16].CopyTo(newTrailer.AsSpan(8));
        BinaryPrimitives.WriteInt64LittleEndian(newTrailer.AsSpan(16), hostLength);
        BinaryPrimitives.WriteInt64LittleEndian(newTrailer.AsSpan(24), blobLength);
        BinaryPrimitives.WriteInt64LittleEndian(newTrailer.AsSpan(32), newManifest.Length);
        SHA256.HashData(newManifest).CopyTo(newTrailer.AsSpan(40));
        output.Write(newTrailer);
        File.WriteAllBytes(setup, output.ToArray());
    }

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
}
