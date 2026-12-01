using System.Text.Json;
using AbAv1Gui.Setup.Engine.Packaging;

namespace AbAv1Gui.Setup.Engine.Installation;

/// <summary>
/// Registro de lo instalado (<c>uninstall\install.json</c>): la única lista de
/// ficheros que la actualización sustituye y la desinstalación borra.
/// </summary>
public sealed record InstallRecord(
    int FormatVersion,
    string Version,
    string Rid,
    bool DesktopShortcut,
    DateTimeOffset InstalledAt,
    IReadOnlyList<string> Files)
{
    public static string PathIn(string installDirectory) =>
        Path.Combine(installDirectory, Product.UninstallDirectory, Product.RecordName);

    /// <summary>Lee y valida el registro; null si no existe o está dañado (instalación dañada).</summary>
    public static InstallRecord? TryRead(string installDirectory, SetupLog? log = null)
    {
        var path = PathIn(installDirectory);
        if (!File.Exists(path)) return null;
        try
        {
            var record = JsonSerializer.Deserialize(File.ReadAllBytes(path), SetupJson.Default.InstallRecord);
            if (record?.Files is null) return null;
            foreach (var file in record.Files) SafePath.ValidateRelative(file);
            return record;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or SetupException)
        {
            log?.Warn($"install.json ilegible o no válido: {ex.Message}");
            return null;
        }
    }
}

/// <summary>Entrada del diario: ruta relativa y si existía antes de empezar (para deshacer).</summary>
public sealed record JournalEntry(string Path, bool Existed);

/// <summary>Valor de registro guardado para restaurarlo en un rollback.</summary>
public sealed record RegistryValueSnapshot(string Name, string Kind, string Data);

/// <summary>Diario de la fase de commit: permite deshacerla tras un fallo o un cierre inesperado.</summary>
public sealed record InstallJournal(
    int FormatVersion,
    bool CreatedTargetDirectory,
    IReadOnlyList<JournalEntry> Entries,
    IReadOnlyList<RegistryValueSnapshot>? UninstallKey,
    IReadOnlyList<RegistryValueSnapshot>? LegacyKey,
    IReadOnlyList<string> ShortcutsBackedUp,
    IReadOnlyList<string> ShortcutsAbsent);
