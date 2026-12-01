using System.Text.Json.Serialization;
using AbAv1Gui.Setup.Engine.Installation;

namespace AbAv1Gui.Setup.Engine.Packaging;

/// <summary>Fichero del payload: ruta relativa ('/'), tamaño y SHA-256 del contenido, y su bloque Brotli.</summary>
public sealed record PackageFile(string Path, long Size, string Sha256, long Offset, long Length);

/// <summary>Inventario del paquete. Campos nuevos deben ser opcionales: el lector ignora los desconocidos.</summary>
public sealed record PackageManifest(
    int FormatVersion,
    string Product,
    string Version,
    string Rid,
    string EntryPoint,
    IReadOnlyList<PackageFile> Files)
{
    public long TotalSize => Files.Sum(f => f.Size);
}

/// <summary>JSON con generación de código: sin reflexión, apto para trimming.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true)]
[JsonSerializable(typeof(PackageManifest))]
[JsonSerializable(typeof(InstallRecord))]
[JsonSerializable(typeof(InstallJournal))]
internal sealed partial class SetupJson : JsonSerializerContext;
