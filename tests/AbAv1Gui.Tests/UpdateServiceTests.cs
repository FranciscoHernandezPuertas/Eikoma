using System.Net;
using System.Security.Cryptography;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Updates;
using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

public class UpdateServiceTests : IDisposable
{
    private static readonly byte[] Payload = [7, 7, 7];
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-01T10:00:00Z");
    private readonly TempDir _temp = new();
    private readonly AppSettings _settings = new();
    private readonly List<string> _requests = [];
    private readonly List<string> _installed = [];
    private readonly List<bool> _resumed = [];
    private readonly List<string> _opened = [];
    private bool _busy;
    private HttpStatusCode _apiStatus = HttpStatusCode.OK;

    public void Dispose() => _temp.Dispose();

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => Task.FromResult(respond(request));
    }

    private UpdateService Make(InstallKind kind = InstallKind.WindowsSetup)
    {
        var release = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "github-release.json"))
            .Replace(string.Concat(Enumerable.Repeat("ab", 32)), Convert.ToHexStringLower(SHA256.HashData(Payload)));
        var http = new HttpClient(new Handler(r =>
        {
            _requests.Add(r.RequestUri!.ToString());
            return r.RequestUri.ToString() == UpdateChecker.LatestUrl
                ? new HttpResponseMessage(_apiStatus) { Content = new StringContent(release) }
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Payload) };
        }));
        return new UpdateService(new UpdateChecker(http), _settings, () => { }, new Version(2, 0, 0), "win-x64", kind,
            () => _busy, (_, file, resume) => { _installed.Add(file); _resumed.Add(resume); }, _opened.Add, _temp.Path, () => Now);
    }

    [Fact]
    public async Task Request_QueueBusy_WaitsUntilIdle()
    {
        var updates = Make();
        await updates.CheckAsync(manual: true);
        _busy = true;
        await updates.RequestUpdateAsync();
        Assert.Empty(_installed);
        Assert.True(updates.ReadyToInstall);

        updates.OnQueueIdle(); // sigue ocupada: nada
        Assert.Empty(_installed);
        _busy = false;
        updates.OnQueueIdle();
        Assert.Single(_installed);
        Assert.True(_resumed.Single()); // se aplazó por la cola: la versión nueva la reanuda
        Assert.False(updates.ReadyToInstall);
    }

    [Fact]
    public async Task Request_QueueIdle_InstallsNow()
    {
        var updates = Make();
        await updates.CheckAsync(manual: true);
        await updates.RequestUpdateAsync();
        Assert.EndsWith("AB-AV1-GUI-win-x64-v2.1.0-Setup.exe", _installed.Single());
        Assert.False(_resumed.Single()); // la cola estaba parada: no arranca sola al volver
    }

    [Fact]
    public async Task Request_Managed_OpensPageWithoutDownload()
    {
        var updates = Make(InstallKind.Managed);
        await updates.CheckAsync(manual: true);
        await updates.RequestUpdateAsync();
        Assert.EndsWith("/releases/tag/v2.1.0", _opened.Single());
        Assert.Empty(_installed);
        Assert.Single(_requests); // solo la API
    }

    [Fact]
    public async Task Check_Disabled_DoesNothingUnlessManual()
    {
        _settings.CheckUpdates = false;
        var updates = Make();
        await updates.CheckAsync(manual: false);
        Assert.Empty(_requests);
        await updates.CheckAsync(manual: true);
        Assert.True(updates.Latest!.Available);
    }

    [Fact]
    public async Task Check_NotDue_Skipped()
    {
        _settings.LastUpdateCheck = Now.AddHours(-2);
        await Make().CheckAsync(manual: false);
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task Check_Failure_KeepsAppRunning_AndStoresError()
    {
        _apiStatus = HttpStatusCode.Forbidden;
        var updates = Make();
        await updates.CheckAsync(manual: false);
        Assert.NotNull(updates.Error);
        Assert.Null(updates.Latest);
        Assert.Equal(Now, _settings.LastUpdateCheck); // el siguiente intento automático es mañana
    }
}
