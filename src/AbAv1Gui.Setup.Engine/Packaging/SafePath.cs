namespace AbAv1Gui.Setup.Engine.Packaging;

/// <summary>
/// Validación de rutas del manifest y de la carpeta de instalación. Las reglas son
/// las de Windows aunque el código corra en otro SO (el empaquetador y los tests
/// son multiplataforma): así un paquete nunca se acepta en un SO y falla en otro.
/// </summary>
public static class SafePath
{
    private static readonly char[] InvalidChars = ['<', '>', ':', '"', '|', '?', '*'];

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Valida una ruta relativa del manifest y la devuelve con separador '/'.
    /// Rechaza rutas absolutas, unidades, flujos alternativos (':'), '..', '.',
    /// segmentos vacíos, nombres de dispositivo y segmentos que Windows recortaría
    /// (punto o espacio final) porque permitirían dos nombres para un mismo fichero.
    /// </summary>
    public static string ValidateRelative(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > 400)
            throw Corrupt(path, "vacía o demasiado larga");
        var normalized = path.Replace('\\', '/');
        if (normalized.StartsWith('/'))
            throw Corrupt(path, "absoluta");
        foreach (var segment in normalized.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or "..")
                throw Corrupt(path, "segmento vacío o de navegación");
            if (segment.IndexOfAny(InvalidChars) >= 0 || segment.Any(c => c < 32))
                throw Corrupt(path, "carácter no permitido");
            if (segment.EndsWith('.') || segment.EndsWith(' ') || segment.StartsWith(' '))
                throw Corrupt(path, "punto o espacio en el borde de un nombre");
            var stem = segment.Split('.')[0];
            if (ReservedNames.Contains(stem))
                throw Corrupt(path, "nombre de dispositivo reservado");
        }
        return normalized;
    }

    /// <summary>Ruta absoluta de <paramref name="relative"/> bajo <paramref name="root"/>; nunca sale de la raíz.</summary>
    public static string Combine(string root, string relative)
    {
        var safe = ValidateRelative(relative);
        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var full = Path.GetFullPath(Path.Combine(rootFull, safe.Replace('/', Path.DirectorySeparatorChar)));
        if (!full.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw Corrupt(relative, "fuera de la carpeta de destino");
        return full;
    }

    /// <summary>
    /// Rechaza junctions/enlaces simbólicos entre la raíz (incluida) y la carpeta de
    /// <paramref name="fullPath"/>: impide que un enlace plantado redirija escrituras
    /// o borrados fuera de la instalación. Se llama justo antes de cada operación.
    /// </summary>
    public static void EnsureNoReparsePoints(string root, string fullPath)
    {
        var rootFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var current = Path.GetDirectoryName(fullPath);
        while (current is not null && current.Length >= rootFull.Length)
        {
            if (Directory.Exists(current) &&
                File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint))
                throw new SetupException(SetupExitCode.AccessDenied,
                    $"La ruta contiene un enlace o junction no permitido: {current}");
            if (current.Length == rootFull.Length) break;
            current = Path.GetDirectoryName(current);
        }
        if (File.Exists(fullPath) && File.GetAttributes(fullPath).HasFlag(FileAttributes.ReparsePoint))
            throw new SetupException(SetupExitCode.AccessDenied, $"El destino es un enlace simbólico: {fullPath}");
    }

    /// <summary>
    /// Normaliza la carpeta de instalación elegida por el usuario o por /DIR.
    /// Rechaza rutas relativas, la raíz de una unidad y la carpeta de Windows.
    /// </summary>
    public static string NormalizeInstallDirectory(string? directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new SetupException(SetupExitCode.InvalidArguments, "La carpeta de instalación está vacía.");
        var trimmed = directory.Trim().Trim('"');
        if (!Path.IsPathFullyQualified(trimmed) || trimmed.IndexOfAny(['<', '>', '"', '|', '?', '*']) >= 0 ||
            trimmed.IndexOf(':', 2) >= 0)
            throw new SetupException(SetupExitCode.InvalidArguments, $"La carpeta de instalación no es una ruta absoluta válida: {directory}");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(trimmed));
        if (Path.GetPathRoot(full) is { } root && Path.TrimEndingDirectorySeparator(root).Equals(full, StringComparison.OrdinalIgnoreCase))
            throw new SetupException(SetupExitCode.InvalidArguments, "No se puede instalar en la raíz de una unidad.");
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (windows.Length > 0 && IsSameOrInside(full, windows))
            throw new SetupException(SetupExitCode.InvalidArguments, "No se puede instalar dentro de la carpeta de Windows.");
        return full;
    }

    public static bool IsSameOrInside(string path, string root)
    {
        var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        var r = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        return p.Equals(r, StringComparison.OrdinalIgnoreCase) ||
               p.StartsWith(r + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    private static SetupException Corrupt(string? path, string reason) =>
        new(SetupExitCode.CorruptPackage, $"Ruta no permitida en el paquete ({reason}): '{path}'");
}
