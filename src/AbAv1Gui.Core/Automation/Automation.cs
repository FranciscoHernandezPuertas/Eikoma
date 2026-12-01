using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Core.Automation;

/// <summary>Franja horaria diaria; si cruza la medianoche (22:00–07:00) también vale.</summary>
public static class TimeWindow
{
    /// <summary>Inicio igual a fin = todo el día.</summary>
    public static bool Contains(TimeOnly now, TimeOnly start, TimeOnly end) =>
        start == end || (start < end ? now >= start && now < end : now >= start || now < end);

    public static DateTime NextStart(DateTime now, TimeOnly start)
    {
        var today = now.Date + start.ToTimeSpan();
        return today > now ? today : today.AddDays(1);
    }

    /// <summary>"HH:mm" del ajuste; null si no se entiende (la UI conserva el valor anterior).</summary>
    public static TimeOnly? Parse(string? text) =>
        TimeOnly.TryParseExact(text?.Trim(), ["H:mm", "HH:mm"], System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var t) ? t : null;
}

/// <summary>Pausa al volver a usar el PC y reanuda tras unos minutos sin tocarlo (con histéresis).</summary>
public sealed class ActivityGate
{
    /// <summary>Menos que esto sin teclado ni ratón = alguien está usando el PC.</summary>
    public static readonly TimeSpan ActiveBelow = TimeSpan.FromSeconds(30);

    public bool Blocked { get; private set; }

    /// <param name="idle">Tiempo sin entrada del usuario; null si el SO no sabe decirlo (no se bloquea nunca).</param>
    public bool Update(TimeSpan? idle, TimeSpan resumeAfter)
    {
        if (idle is null) Blocked = false;
        else if (idle < ActiveBelow) Blocked = true;
        else if (idle >= resumeAfter) Blocked = false;
        return Blocked;
    }
}

public enum AutoAction { None, Start, Pause, Resume }

public static class AutoPilot
{
    /// <param name="allowed">Dentro del horario y sin nadie usando el PC (si esas opciones están activas).</param>
    /// <param name="pausedByUs">La pausa actual la puso la automatización (una pausa del usuario no se toca).</param>
    /// <param name="startNow">Se acaba de abrir la franja horaria o han llegado vídeos de una carpeta vigilada.</param>
    public static AutoAction Decide(bool allowed, bool running, bool paused, bool pausedByUs, bool hasPending, bool startNow) => allowed switch
    {
        true when running && paused && pausedByUs => AutoAction.Resume,
        true when !running && hasPending && startNow => AutoAction.Start,
        false when running && !paused => AutoAction.Pause,
        _ => AutoAction.None,
    };
}

/// <summary>Perfil por carpeta: gana la carpeta más concreta que contiene al archivo.</summary>
public sealed record FolderProfile(string Folder, EncodeProfile Profile);

public static class ProfileRules
{
    public static EncodeProfile For(string path, AppSettings s)
    {
        var full = Path.GetFullPath(path);
        return s.FolderProfiles
            .Where(f => IsUnder(full, f.Folder))
            .OrderByDescending(f => f.Folder.Length)
            .Select(f => f.Profile)
            .FirstOrDefault() ?? s.Profile;
    }

    public static bool IsUnder(string fullPath, string folder)
    {
        var dir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)) + Path.DirectorySeparatorChar;
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return fullPath.StartsWith(dir, comparison);
    }
}

public static class FolderWatch
{
    /// <summary>Un vídeo modificado hace menos de esto puede estar aún copiándose o descargándose.</summary>
    public static readonly TimeSpan SettleTime = TimeSpan.FromMinutes(2);

    /// <summary>Vídeos que no se habían visto y ya no cambian.</summary>
    public static IReadOnlyList<string> NewFiles(IEnumerable<string> scanned, IReadOnlySet<string> seen, Func<string, DateTime> lastWriteUtc,
        DateTime nowUtc) =>
        scanned.Where(p => !seen.Contains(p) && nowUtc - lastWriteUtc(p) >= SettleTime).ToList();
}
