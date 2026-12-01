using AbAv1Gui.Core.Automation;
using AbAv1Gui.Core.Naming;
using AbAv1Gui.Core.Persistence;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Desktop.ViewModels;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Horario, pausa por uso del PC, despertar y mantener despierto. Tick() corre cada pocos segundos en el hilo de UI;
/// una pausa o una parada del usuario nunca se deshace desde aquí.
/// </summary>
public sealed class AutomationService
{
    private readonly AppSettings _s;
    private readonly QueueViewModel _q;
    private readonly Func<TimeSpan?> _idle;
    private readonly Func<DateTime> _now;
    private readonly ActivityGate _gate = new();
    private bool _wasInSchedule;
    private bool _pendingStart;
    private DateTime? _armed;

    public AutomationService(AppSettings settings, QueueViewModel queue, Func<TimeSpan?> idle, Func<DateTime> now)
    {
        _s = settings;
        _q = queue;
        _idle = idle;
        _now = now;
        _wasInSchedule = InSchedule(now()); // arrancar ya dentro de la franja no cuenta como "se abre"
    }

    public bool InSchedule(DateTime now) => !_s.ScheduleEnabled || TimeWindow.Contains(TimeOnly.FromDateTime(now),
        TimeWindow.Parse(_s.ScheduleStart) ?? default, TimeWindow.Parse(_s.ScheduleEnd) ?? default);

    /// <summary>Llegaron vídeos vigilados: se arranca en cuanto se pueda (horario y uso del PC mandan).</summary>
    public void RequestStart() => _pendingStart = true;

    public void Tick()
    {
        var now = _now();
        var inSchedule = InSchedule(now);
        if (_s.ScheduleEnabled && inSchedule && !_wasInSchedule) _pendingStart = true;
        _wasInSchedule = inSchedule;

        var blocked = _gate.Update(_s.PauseWhenActive ? _idle() : null, TimeSpan.FromMinutes(_s.IdleMinutes));
        var busy = _q.IsRunning || _q.PostActionCountdown is not null;
        switch (AutoPilot.Decide(inSchedule && !blocked, busy, _q.IsHardPaused, _q.PausedByAutomation, _q.HasPending, _pendingStart))
        {
            case AutoAction.Start: _ = _q.StartAsync(); break;
            case AutoAction.Pause: _q.AutoPause(); break;
            case AutoAction.Resume: _q.AutoResume(); break;
        }
        if (_q.IsRunning || !_q.HasPending) _pendingStart = false;

        KeepAwake.Set(_q.IsRunning && !_q.IsHardPaused);
        ArmWake(now);
    }

    private void ArmWake(DateTime now)
    {
        DateTime? target = _s.ScheduleEnabled && _s.WakeToStart && WakeTimer.IsSupported && TimeWindow.Parse(_s.ScheduleStart) is { } start
            ? TimeWindow.NextStart(now, start)
            : null;
        if (target == _armed) return;
        _armed = target;
        if (target is { } t) WakeTimer.Arm(t); else WakeTimer.Disarm();
    }
}

/// <summary>Carpetas vigiladas: lo que ya había al añadirlas, o ya se vio, no vuelve a entrar en la cola.</summary>
public sealed class FolderWatcher(AppSettings settings, AtomicJsonStore<HashSet<string>> store)
{
    private static readonly IReadOnlySet<string> NoDone = new HashSet<string>();
    private readonly HashSet<string> _seen = store.Load(() => new HashSet<string>());

    public void MarkSeen(IEnumerable<string?> paths)
    {
        lock (_seen)
        {
            var changed = false;
            foreach (var p in paths.OfType<string>()) changed |= _seen.Add(p);
            if (changed) store.Save(_seen);
        }
    }

    /// <summary>Al añadir una carpeta: sus vídeos actuales no son "nuevos".</summary>
    public void Baseline(string folder) => MarkSeen(Scan(folder));

    /// <summary>Vídeos nuevos que ya terminaron de copiarse; quedan marcados como vistos. Puede tardar: fuera del hilo de UI.</summary>
    public IReadOnlyList<string> Poll(DateTime nowUtc)
    {
        IReadOnlySet<string> seen;
        lock (_seen) seen = _seen.ToHashSet();
        var found = settings.WatchedFolders.ToList()
            .SelectMany(f => FolderWatch.NewFiles(Scan(f), seen, File.GetLastWriteTimeUtc, nowUtc))
            .Distinct()
            .ToList();
        MarkSeen(found);
        return found;
    }

    private static IReadOnlyList<string> Scan(string folder)
    {
        try { return Directory.Exists(folder) ? LibraryScanner.Scan(folder, NoDone) : []; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; } // disco de red caído: otra vez será
    }
}
