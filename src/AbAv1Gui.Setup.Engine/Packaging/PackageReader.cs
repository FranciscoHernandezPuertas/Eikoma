using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace AbAv1Gui.Setup.Engine.Packaging;

/// <summary>
/// Lee el paquete incrustado al final de un Setup.exe. Valida el trailer, el hash
/// del manifest y cada ruta antes de exponer nada; cada fichero se verifica
/// (tamaño exacto y SHA-256) mientras se extrae.
/// </summary>
public sealed class PackageReader
{
    private readonly long _blobStart;

    private PackageReader(string path, long hostLength, long blobStart, PackageManifest manifest)
    {
        PackagePath = path;
        HostLength = hostLength;
        _blobStart = blobStart;
        Manifest = manifest;
    }

    public string PackagePath { get; }
    public long HostLength { get; }
    public PackageManifest Manifest { get; }

    /// <summary>
    /// Abre el paquete. Devuelve null si el ejecutable no lleva paquete (el
    /// desinstalador es el instalador sin payload); lanza <see cref="SetupException"/>
    /// con <see cref="SetupExitCode.CorruptPackage"/> si lo lleva pero está dañado.
    /// </summary>
    public static PackageReader? TryOpen(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        var trailerEnd = FindTrailerEnd(stream);
        if (trailerEnd < 0) return null;

        Span<byte> trailer = stackalloc byte[PackageFormat.TrailerSize];
        stream.Position = trailerEnd - PackageFormat.TrailerSize;
        stream.ReadExactly(trailer);

        var format = BinaryPrimitives.ReadUInt32LittleEndian(trailer[8..]);
        if (format != PackageFormat.Version)
            throw Corrupt($"Formato de paquete {format} no compatible (este instalador lee el {PackageFormat.Version}).");
        var hostLength = BinaryPrimitives.ReadInt64LittleEndian(trailer[16..]);
        var blobLength = BinaryPrimitives.ReadInt64LittleEndian(trailer[24..]);
        var manifestLength = BinaryPrimitives.ReadInt64LittleEndian(trailer[32..]);
        if (hostLength <= 0 || blobLength < 0 || manifestLength is <= 0 or > 16 * 1024 * 1024 ||
            hostLength + blobLength + manifestLength + PackageFormat.TrailerSize != trailerEnd)
            throw Corrupt("Las longitudes del paquete no cuadran con el tamaño del fichero.");

        var manifestBytes = new byte[manifestLength];
        stream.Position = hostLength + blobLength;
        stream.ReadExactly(manifestBytes);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(manifestBytes), trailer[40..72]))
            throw Corrupt("El manifest no coincide con su hash: paquete dañado o manipulado.");

        PackageManifest manifest;
        try
        {
            manifest = JsonSerializer.Deserialize(manifestBytes, SetupJson.Default.PackageManifest)
                       ?? throw Corrupt("Manifest vacío.");
        }
        catch (JsonException ex)
        {
            throw Corrupt($"Manifest ilegible: {ex.Message}");
        }
        Validate(manifest, blobLength);
        return new PackageReader(path, hostLength, hostLength, manifest);
    }

    internal static void Validate(PackageManifest manifest, long blobLength)
    {
        if (manifest.FormatVersion != PackageFormat.Version) throw Corrupt("Versión de manifest no compatible.");
        if (!Version.TryParse(manifest.Version, out _)) throw Corrupt($"Versión de producto no válida: {manifest.Version}");
        if (manifest.Files is not { Count: > 0 }) throw Corrupt("El manifest no contiene ficheros.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in manifest.Files)
        {
            var path = SafePath.ValidateRelative(file.Path);
            if (path != file.Path) throw Corrupt($"Ruta no canónica: {file.Path}");
            if (PackageWriter.IsReserved(path)) throw Corrupt($"Ruta reservada para el instalador: {path}");
            if (!seen.Add(path)) throw Corrupt($"Ruta duplicada: {path}");
            if (file.Size < 0 || file.Length <= 0 || file.Offset < 0 || file.Offset > blobLength - file.Length)
                throw Corrupt($"Bloque fuera del paquete: {path}");
            if (file.Sha256 is not { Length: 64 } || !file.Sha256.All(char.IsAsciiHexDigitLower))
                throw Corrupt($"SHA-256 no válido: {path}");
        }
        if (!seen.Contains(manifest.EntryPoint)) throw Corrupt($"Falta el ejecutable principal {manifest.EntryPoint}.");
    }

    /// <summary>Extrae un fichero a <paramref name="destination"/> verificando tamaño y SHA-256; si no cuadra, lo borra.</summary>
    public void Extract(PackageFile file, string destination, Action<long>? onBytes = null, CancellationToken ct = default)
    {
        try
        {
            using (var output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                Decode(file, output, onBytes, ct);
        }
        catch
        {
            TryDelete(destination);
            throw;
        }
    }

    /// <summary>Comprueba el paquete entero sin escribir nada (modo /VERIFY).</summary>
    public void VerifyAll(Action<long>? onBytes = null, CancellationToken ct = default) =>
        ForEachFile(Manifest.Files, file => Decode(file, Stream.Null, onBytes, ct), ct);

    /// <summary>
    /// Paralelo acotado (E/S + Brotli) que relanza la primera excepción tal cual:
    /// sin desenvolver, una AggregateException ocultaría el código de salida.
    /// </summary>
    internal static void ForEachFile(IEnumerable<PackageFile> files, Action<PackageFile> body, CancellationToken ct)
    {
        try
        {
            Parallel.ForEach(files, new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 1, 4) }, body);
        }
        catch (AggregateException ex) when (ex.InnerExceptions.Count > 0)
        {
            var first = ex.InnerExceptions.FirstOrDefault(e => e is SetupException) ?? ex.InnerExceptions[0];
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(first).Throw();
        }
    }

    private void Decode(PackageFile file, Stream output, Action<long>? onBytes, CancellationToken ct)
    {
        var compressed = new byte[file.Length];
        using (var source = new FileStream(PackagePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
        {
            source.Position = _blobStart + file.Offset;
            source.ReadExactly(compressed);
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var brotli = new BrotliStream(new MemoryStream(compressed, writable: false), CompressionMode.Decompress);
        var buffer = new byte[81920];
        long total = 0;
        try
        {
            int read;
            while ((read = brotli.Read(buffer)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                total += read;
                // Corta en cuanto se pasa del tamaño declarado (bomba de descompresión).
                if (total > file.Size) throw Corrupt($"El contenido de {file.Path} es mayor de lo declarado.");
                hash.AppendData(buffer, 0, read);
                output.Write(buffer, 0, read);
                onBytes?.Invoke(read);
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException)
        {
            throw Corrupt($"Bloque dañado en {file.Path}: {ex.Message}");
        }
        if (total != file.Size) throw Corrupt($"Tamaño incorrecto en {file.Path}.");
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != file.Sha256)
            throw Corrupt($"SHA-256 incorrecto en {file.Path}: paquete dañado o manipulado.");
    }

    /// <summary>
    /// Copia el ejecutable del instalador sin el payload (será el desinstalador).
    /// Si el Setup.exe estaba firmado, se anula la entrada de seguridad del PE: la
    /// firma cubría el fichero completo y en la copia ya no sería válida.
    /// </summary>
    public void CopyHost(string destination)
    {
        var bytes = new byte[HostLength];
        using (var source = new FileStream(PackagePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            source.ReadExactly(bytes);
        if (SecurityDirectoryOffset(bytes) is { } entry && entry + 8 <= bytes.Length)
            bytes.AsSpan(entry, 8).Clear();
        File.WriteAllBytes(destination, bytes);
    }

    /// <summary>
    /// Final del trailer: el fin del fichero, o justo antes de la tabla de
    /// certificados Authenticode (que signtool alinea a 8 bytes con relleno).
    /// Devuelve -1 si el fichero no lleva paquete.
    /// </summary>
    private static long FindTrailerEnd(FileStream stream)
    {
        if (HasMagicAt(stream, stream.Length)) return stream.Length;

        var header = new byte[Math.Min(4096, stream.Length)];
        stream.Position = 0;
        stream.ReadExactly(header);
        if (SecurityDirectoryOffset(header) is not { } entry || entry + 8 > header.Length) return -1;
        var certOffset = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(entry));
        var certSize = BinaryPrimitives.ReadUInt32LittleEndian(header.AsSpan(entry + 4));
        if (certOffset == 0 || certOffset + (long)certSize != stream.Length) return -1;
        for (var padding = 0; padding < 8; padding++)
            if (HasMagicAt(stream, certOffset - padding)) return certOffset - padding;
        return -1;
    }

    private static bool HasMagicAt(FileStream stream, long trailerEnd)
    {
        if (trailerEnd < PackageFormat.TrailerSize) return false;
        Span<byte> magic = stackalloc byte[8];
        stream.Position = trailerEnd - PackageFormat.TrailerSize;
        stream.ReadExactly(magic);
        return magic.SequenceEqual(PackageFormat.Magic);
    }

    /// <summary>Posición de IMAGE_DIRECTORY_ENTRY_SECURITY en la cabecera PE (null si no es un PE).</summary>
    private static int? SecurityDirectoryOffset(ReadOnlySpan<byte> header)
    {
        if (header.Length < 0x40 || header[0] != 'M' || header[1] != 'Z') return null;
        var pe = BinaryPrimitives.ReadInt32LittleEndian(header[0x3C..]);
        if (pe <= 0 || pe + 26 > header.Length || !header.Slice(pe, 4).SequenceEqual("PE\0\0"u8)) return null;
        var optional = pe + 24;
        var magic = BinaryPrimitives.ReadUInt16LittleEndian(header[optional..]);
        // Directorio de datos: offset 96 (PE32) o 112 (PE32+); la entrada 4 es la de seguridad.
        return magic switch { 0x10B => optional + 96 + 32, 0x20B => optional + 112 + 32, _ => null };
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static SetupException Corrupt(string message) => new(SetupExitCode.CorruptPackage, message);
}
