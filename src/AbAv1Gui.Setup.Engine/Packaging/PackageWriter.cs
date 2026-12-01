using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace AbAv1Gui.Setup.Engine.Packaging;

/// <summary>
/// Formato del Setup.exe (v1):
/// <code>
/// [ejecutable del instalador][bloques Brotli][manifest JSON UTF-8][trailer 72 B]
/// trailer = "VOSETUP\0" | formato u32 | flags u32 | hostLength i64 | blobLength i64 | manifestLength i64 | SHA-256(manifest)
/// </code>
/// El trailer va al final para que el ejecutable se lea a sí mismo sin ficheros
/// auxiliares; si se firma con Authenticode, la firma queda detrás y el lector lo
/// resuelve con la tabla de certificados del PE (ver <see cref="PackageReader"/>).
/// </summary>
public static class PackageFormat
{
    public const int Version = 1;
    public const int TrailerSize = 72;
    public static ReadOnlySpan<byte> Magic => "VOSETUP\0"u8;

    /// <summary>Calidad 11 y ventana 2^24: el máximo de Brotli; la descompresión sigue siendo rápida.</summary>
    internal const int BrotliQuality = 11;
    internal const int BrotliWindow = 24;

    internal static byte[] BuildTrailer(long hostLength, long blobLength, long manifestLength, ReadOnlySpan<byte> manifestHash)
    {
        var trailer = new byte[TrailerSize];
        Magic.CopyTo(trailer);
        BinaryPrimitives.WriteUInt32LittleEndian(trailer.AsSpan(8), Version);
        BinaryPrimitives.WriteUInt32LittleEndian(trailer.AsSpan(12), 0);
        BinaryPrimitives.WriteInt64LittleEndian(trailer.AsSpan(16), hostLength);
        BinaryPrimitives.WriteInt64LittleEndian(trailer.AsSpan(24), blobLength);
        BinaryPrimitives.WriteInt64LittleEndian(trailer.AsSpan(32), manifestLength);
        manifestHash.CopyTo(trailer.AsSpan(40));
        return trailer;
    }
}

/// <summary>Genera el Setup.exe a partir del ejecutable del instalador y de la carpeta publicada de la app.</summary>
public static class PackageWriter
{
    public static PackageManifest Create(string hostExe, string payloadDirectory, string version, string rid,
        string outputPath, string entryPoint = Product.ExeName, Action<string>? log = null)
    {
        if (!File.Exists(hostExe)) throw new FileNotFoundException("No existe el ejecutable del instalador.", hostExe);
        if (!Directory.Exists(payloadDirectory)) throw new DirectoryNotFoundException(payloadDirectory);
        if (!System.Version.TryParse(version, out _)) throw new ArgumentException($"Versión no válida: {version}", nameof(version));

        var root = Path.GetFullPath(payloadDirectory);
        var sources = Directory.EnumerateFiles(root, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                AttributesToSkip = 0,
            })
            .Select(full => (Full: full, Relative: SafePath.ValidateRelative(Path.GetRelativePath(root, full))))
            .OrderBy(f => f.Relative, StringComparer.Ordinal)
            .ToArray();

        if (sources.Length == 0) throw new InvalidOperationException("El payload está vacío.");
        if (!sources.Any(s => s.Relative == entryPoint))
            throw new InvalidOperationException($"El payload no contiene el ejecutable {entryPoint}.");
        var duplicate = sources.GroupBy(s => s.Relative, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null) throw new InvalidOperationException($"Ruta duplicada (sin distinguir mayúsculas): {duplicate.Key}");
        var reserved = sources.FirstOrDefault(s => IsReserved(s.Relative));
        if (reserved.Relative is not null) throw new InvalidOperationException($"Ruta reservada para el instalador: {reserved.Relative}");
        foreach (var source in sources)
            if (File.GetAttributes(source.Full).HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidOperationException($"El payload no puede contener enlaces: {source.Relative}");

        // Compresión en paralelo, fichero a fichero (cada bloque es independiente,
        // así la extracción también se paraleliza y un byte dañado afecta a un solo fichero).
        var blobs = new byte[sources.Length][];
        var hashes = new string[sources.Length];
        var sizes = new long[sources.Length];
        Parallel.For(0, sources.Length, i =>
        {
            var data = File.ReadAllBytes(sources[i].Full);
            sizes[i] = data.LongLength;
            hashes[i] = Convert.ToHexStringLower(SHA256.HashData(data));
            var buffer = new byte[BrotliEncoder.GetMaxCompressedLength(Math.Max(1, data.Length))];
            if (!BrotliEncoder.TryCompress(data, buffer, out var written, PackageFormat.BrotliQuality, PackageFormat.BrotliWindow))
                throw new InvalidOperationException($"No se pudo comprimir {sources[i].Relative}.");
            blobs[i] = buffer[..written];
        });

        var files = new List<PackageFile>(sources.Length);
        long offset = 0;
        for (var i = 0; i < sources.Length; i++)
        {
            files.Add(new PackageFile(sources[i].Relative, sizes[i], hashes[i], offset, blobs[i].LongLength));
            offset += blobs[i].LongLength;
        }

        var manifest = new PackageManifest(PackageFormat.Version, Product.DisplayName, version, rid, entryPoint, files);
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, SetupJson.Default.PackageManifest);

        var temporary = outputPath + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        long hostLength;
        using (var output = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            using (var host = File.OpenRead(hostExe))
            {
                hostLength = host.Length;
                host.CopyTo(output);
            }
            foreach (var blob in blobs) output.Write(blob);
            output.Write(manifestBytes);
            output.Write(PackageFormat.BuildTrailer(hostLength, offset, manifestBytes.LongLength, SHA256.HashData(manifestBytes)));
        }
        File.Move(temporary, outputPath, overwrite: true);
        log?.Invoke($"{files.Count} ficheros, {manifest.TotalSize:N0} B → {offset:N0} B comprimidos; instalador {hostLength:N0} B.");
        return manifest;
    }

    /// <summary>Rutas que escribe el propio instalador: el payload no puede pisarlas.</summary>
    internal static bool IsReserved(string relative) =>
        relative.StartsWith(Product.UninstallDirectory + "/", StringComparison.OrdinalIgnoreCase) ||
        relative.StartsWith(Product.WorkDirectory + "/", StringComparison.OrdinalIgnoreCase) ||
        relative.Equals(Product.UninstallDirectory, StringComparison.OrdinalIgnoreCase) ||
        relative.Equals(Product.WorkDirectory, StringComparison.OrdinalIgnoreCase);
}
