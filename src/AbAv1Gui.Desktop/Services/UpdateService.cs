using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Updates;

namespace AbAv1Gui.Desktop.Services;

/// <param name="queueBusy">true mientras no se puede instalar: cola en marcha (o en pausa), cuenta atrás de la
/// acción final o ventana cerrándose.</param>
/// <summary>
/// Estado de las actualizaciones: comprueba (al arrancar y una vez al día, o a mano), descarga verificada y
/// aplica. Nunca instala con la cola en marcha: deja la descarga lista y espera a <see cref="OnQueueIdle"/>.
/// </summary>
public sealed class UpdateService(
    UpdateChecker checker, AppSettings settings, Action save, Version current, string rid, InstallKind kind,
    Func<bool> queueBusy, Action<UpdateInfo, string, bool> install, Action<string> openUrl, string downloadDir,
    Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _now = clock ?? (() => DateTimeOffset.Now);
    private string? _downloaded;
    private bool _deferred;

    public Version Current => current;
    public UpdateInfo? Latest { get; private set; }
    /// <summary>Clave i18n (con argumentos tras "|") del último fallo; null si fue bien.</summary>
    public string? Error { get; private set; }
    public bool IsBusy { get; private set; }
    /// <summary>Descargada y a la espera de que la cola se pare.</summary>
    public bool ReadyToInstall { get; private set; }
    public double Progress { get; private set; }

    public event Action? Changed;

    public async Task CheckAsync(bool manual, CancellationToken ct = default)
    {
        if (IsBusy) return;
        if (!manual && (!settings.CheckUpdates || !UpdateChecker.IsDue(settings.LastUpdateCheck, _now()))) return;
        IsBusy = true;
        Changed?.Invoke();
        try
        {
            var info = await checker.CheckAsync(current, rid, kind, ct);
            settings.LastUpdateCheck = _now();
            save();
            Error = info is null ? "update.checkFailed" : null;
            if (info is not null) Latest = info;
        }
        finally
        {
            IsBusy = false;
            Changed?.Invoke();
        }
    }

    public async Task RequestUpdateAsync(CancellationToken ct = default)
    {
        if (IsBusy || Latest is not { Available: true } info) return;
        if (info.Asset is null)
        {
            openUrl(info.PageUrl);
            return;
        }
        if (_downloaded is null)
        {
            IsBusy = true;
            Error = null;
            Changed?.Invoke();
            try
            {
                var progress = new Progress<double>(p => { Progress = p; Changed?.Invoke(); });
                _downloaded = await checker.DownloadAsync(info.Asset, downloadDir, progress, ct);
            }
            catch (Exception ex) when (ex is InvalidDataException or HttpRequestException or IOException or UnauthorizedAccessException or TimeoutException
                                           || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                Error = $"update.downloadFailed|{ex.Message}";
                return;
            }
            finally
            {
                IsBusy = false;
                Changed?.Invoke();
            }
        }
        ReadyToInstall = true;
        // Aplazada por la cola: la versión nueva la reanuda (--resume). Pedida con la cola parada, no.
        _deferred = queueBusy();
        OnQueueIdle();
    }

    /// <summary>La cola se ha parado (terminó, se detuvo o se vació): si hay una actualización lista, se aplica.</summary>
    public void OnQueueIdle()
    {
        if (!ReadyToInstall || _downloaded is null || Latest is null || queueBusy())
        {
            Changed?.Invoke();
            return;
        }
        ReadyToInstall = false;
        Changed?.Invoke();
        install(Latest, _downloaded, _deferred);
    }
}
