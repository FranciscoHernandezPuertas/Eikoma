namespace AbAv1Gui.Setup.Engine;

public enum SetupMode { Install, Uninstall, Verify, Help }

/// <summary>
/// Argumentos con la sintaxis de Inno Setup (<c>/NOMBRE</c> o <c>/NOMBRE=valor</c>,
/// sin distinguir mayúsculas) para no romper scripts existentes. Cualquier
/// argumento desconocido o valor inválido es un error: nunca se ignora en silencio.
/// </summary>
public sealed record SetupCommandLine(
    SetupMode Mode,
    bool Silent,
    bool VerySilent,
    bool SuppressMessageBoxes,
    string? Directory,
    string? Language,
    string? LogPath,
    bool? DesktopShortcut,
    bool UpdateOnly,
    bool Relaunch = false,
    bool RelaunchResume = false)
{
    public static readonly string[] Languages = ["en", "es"];

    /// <summary>Sin ventana alguna (/VERYSILENT) o sin asistente (/SILENT, solo progreso).</summary>
    public bool Unattended => Silent || VerySilent;

    public static SetupCommandLine Parse(IEnumerable<string> args)
    {
        var line = new SetupCommandLine(SetupMode.Install, false, false, false, null, null, null, null, false);
        foreach (var raw in args)
        {
            var arg = raw.Trim();
            if (arg.Length < 2 || arg[0] is not ('/' or '-'))
                throw Invalid($"Argumento no reconocido: {raw}");
            var body = arg.TrimStart('/', '-');
            var separator = body.IndexOf('=');
            var name = (separator < 0 ? body : body[..separator]).ToUpperInvariant();
            string? value = separator < 0 ? null : body[(separator + 1)..].Trim().Trim('"');

            line = name switch
            {
                "SILENT" => line with { Silent = true },
                "VERYSILENT" => line with { VerySilent = true },
                "SUPPRESSMSGBOXES" => line with { SuppressMessageBoxes = true },
                "NORESTART" => line, // nunca se reinicia: se acepta por compatibilidad con Inno
                "UNINSTALL" => line with { Mode = SetupMode.Uninstall },
                "VERIFY" => line with { Mode = SetupMode.Verify },
                "UPDATE" => line with { UpdateOnly = true },
                "RELAUNCH" => line with { Relaunch = true, RelaunchResume = ParseRelaunch(value) },
                "HELP" or "?" => line with { Mode = SetupMode.Help },
                "DIR" => line with { Directory = Required(name, value) },
                "LOG" => line with { LogPath = string.IsNullOrEmpty(value) ? SetupLog.DefaultPath() : value },
                "LANG" => line with { Language = ParseLanguage(Required(name, value)) },
                "TASKS" or "MERGETASKS" => line with { DesktopShortcut = ParseTasks(value ?? "") },
                _ => throw Invalid($"Argumento no reconocido: {raw}"),
            };
        }
        return line;
    }

    public const string Usage =
        """
        AB-AV1 GUI Setup
          /SILENT              Sin asistente: solo muestra el progreso.
          /VERYSILENT          Sin ninguna ventana.
          /SUPPRESSMSGBOXES    Sin mensajes ni diálogos de error.
          /NORESTART           Aceptado por compatibilidad (nunca se reinicia).
          /DIR="ruta"          Carpeta de instalación (por defecto %LOCALAPPDATA%\Programs\AB-AV1 GUI).
          /LANG=es             Idioma: en, es.
          /TASKS="desktopicon" Crea el acceso del escritorio ("!desktopicon" o "" lo quita).
          /LOG[="ruta"]        Ruta del log (por defecto %TEMP%\AB-AV1-GUI-Setup-*.log).
          /UPDATE              Solo actualiza: falla si no hay una instalación previa.
          /RELAUNCH[=resume]   Desatendido: al terminar bien, abre la app (con =resume, reanudando la cola).
          /VERIFY              Comprueba la integridad del paquete y sale.
          /UNINSTALL           Desinstala (lo usa Configuración > Aplicaciones).
        Códigos de salida: 0 bien, 1 error, 2 argumentos, 3 cancelado, 4 paquete dañado, 5 sin espacio,
          6 sin permiso, 7 ficheros en uso, 8 ya instalado en otra carpeta, 9 actualización fallida,
          10 desinstalación fallida, 11 no instalado, 12 sistema no compatible.
        """;

    private static bool ParseRelaunch(string? value) => value switch
    {
        null or "" => false,
        _ when value.Equals("resume", StringComparison.OrdinalIgnoreCase) => true,
        _ => throw Invalid($"/RELAUNCH solo admite =resume: {value}"),
    };

    private static string Required(string name, string? value) =>
        string.IsNullOrWhiteSpace(value) ? throw Invalid($"/{name} necesita un valor.") : value;

    private static string ParseLanguage(string value) =>
        Languages.FirstOrDefault(l => l.Equals(value, StringComparison.OrdinalIgnoreCase))
        ?? throw Invalid($"Idioma no soportado: {value} (usa {string.Join(", ", Languages)}).");

    /// <summary>Única tarea del .iss: "desktopicon". "!desktopicon" la desactiva.</summary>
    private static bool ParseTasks(string value)
    {
        var selected = false;
        foreach (var task in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var negated = task.StartsWith('!');
            if (!task.TrimStart('!').Equals("desktopicon", StringComparison.OrdinalIgnoreCase))
                throw Invalid($"Tarea desconocida: {task} (solo existe desktopicon).");
            selected = !negated;
        }
        return selected;
    }

    private static SetupException Invalid(string message) => new(SetupExitCode.InvalidArguments, message);
}
