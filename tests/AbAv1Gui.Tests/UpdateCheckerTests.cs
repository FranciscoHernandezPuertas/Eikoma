using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using AbAv1Gui.Core.Updates;

namespace AbAv1Gui.Tests;

public class UpdateCheckerTests
{
    private static readonly Version Current = new(2, 0, 0);

    private static JsonElement Release(Action<Dictionary<string, object?>>? change = null)
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "github-release.json"));
        if (change is null) return JsonDocument.Parse(json).RootElement;
        var dict = JsonSerializer.Deserialize<Dictionary<string, object?>>(json)!;
        change(dict);
        return JsonDocument.Parse(JsonSerializer.Serialize(dict)).RootElement;
    }

    /// <summary>Responde con lo que diga la función; registra las URLs pedidas.</summary>
    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request.RequestUri!.ToString());
            return Task.FromResult(respond(request));
        }
    }

    [Fact]
    public void Parse_NewerTag_PicksSetupForWindows()
    {
        var info = UpdateChecker.Parse(Release(), Current, "win-x64", InstallKind.WindowsSetup);
        Assert.True(info.Available);
        Assert.Equal(new Version(2, 1, 0), info.Latest);
        Assert.Equal("AB-AV1-GUI-win-x64-v2.1.0-Setup.exe", info.Asset!.Name);
        Assert.Equal(string.Concat(Enumerable.Repeat("ab", 32)), info.Asset.Sha256);
        Assert.EndsWith("/releases/tag/v2.1.0", info.PageUrl);
    }

    [Fact]
    public void Parse_PicksAppImage_ForAppImageKind() =>
        Assert.Equal("AB-AV1-GUI-linux-x64-v2.1.0.AppImage", UpdateChecker.Parse(Release(), Current, "linux-x64", InstallKind.AppImage).Asset!.Name);

    [Fact]
    public void Parse_PicksTarGz_ForPortable()
    {
        var info = UpdateChecker.Parse(Release(), Current, "osx-x64", InstallKind.Portable);
        Assert.Equal("AB-AV1-GUI-osx-x64-v2.1.0.tar.gz", info.Asset!.Name);
        Assert.Null(info.Asset.Sha256); // sin digest: se usará el .sha256 de al lado
        Assert.EndsWith("AB-AV1-GUI-osx-x64-v2.1.0.tar.gz.sha256", info.Asset.Sha256Url);
    }

    [Fact]
    public void Parse_Managed_HasNoAsset_ButIsAvailable()
    {
        var info = UpdateChecker.Parse(Release(), Current, "linux-x64", InstallKind.Managed);
        Assert.True(info.Available);
        Assert.Null(info.Asset);
    }

    [Theory]
    [InlineData("v2.0.0")]
    [InlineData("v1.9.9")]
    public void Parse_SameOrOlderTag_NotAvailable(string tag) =>
        Assert.False(UpdateChecker.Parse(Release(d => d["tag_name"] = tag), Current, "win-x64", InstallKind.WindowsSetup).Available);

    [Fact]
    public void Parse_NonSemverTagOrPrerelease_NotAvailable()
    {
        Assert.False(UpdateChecker.Parse(Release(d => d["tag_name"] = "nightly"), Current, "win-x64", InstallKind.WindowsSetup).Available);
        Assert.False(UpdateChecker.Parse(Release(d => d["tag_name"] = "v2.1.0-beta"), Current, "win-x64", InstallKind.WindowsSetup).Available);
        Assert.False(UpdateChecker.Parse(Release(d => d["prerelease"] = true), Current, "win-x64", InstallKind.WindowsSetup).Available);
    }

    [Fact]
    public void Parse_NoAssetForRid_NotAvailable() =>
        Assert.False(UpdateChecker.Parse(Release(), Current, "linux-arm64", InstallKind.AppImage).Available);

    [Fact]
    public async Task Download_WrongHash_ThrowsAndDeletes()
    {
        using var temp = new TempDir();
        var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) }));
        var asset = new UpdateAsset("x-Setup.exe", "https://example.test/x-Setup.exe", new string('0', 64), null);
        await Assert.ThrowsAsync<InvalidDataException>(() => new UpdateChecker(http).DownloadAsync(asset, temp.Path, null, CancellationToken.None));
        Assert.Empty(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public async Task Download_HashFromSidecar_Verifies()
    {
        using var temp = new TempDir();
        byte[] payload = [1, 2, 3];
        var hash = Convert.ToHexStringLower(SHA256.HashData(payload));
        var http = new HttpClient(new FakeHandler(r => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = r.RequestUri!.AbsolutePath.EndsWith(".sha256") ? new StringContent($"{hash}  x.tar.gz\n") : new ByteArrayContent(payload),
        }));
        var asset = new UpdateAsset("x.tar.gz", "https://example.test/x.tar.gz", null, "https://example.test/x.tar.gz.sha256");
        var path = await new UpdateChecker(http).DownloadAsync(asset, temp.Path, null, CancellationToken.None);
        Assert.Equal(payload, File.ReadAllBytes(path));
    }

    /// <summary>Cabeceras sí, datos nunca: la conexión colgada no deja la descarga "en curso" para siempre.</summary>
    private sealed class StalledStream : Stream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return 0;
        }

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Download_Stalled_TimesOutAndDeletes()
    {
        using var temp = new TempDir();
        var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StalledStream()) }));
        var checker = new UpdateChecker(http) { IdleTimeout = TimeSpan.FromMilliseconds(200) };
        var asset = new UpdateAsset("x-Setup.exe", "https://example.test/x-Setup.exe", new string('0', 64), null);
        await Assert.ThrowsAsync<TimeoutException>(() => checker.DownloadAsync(asset, temp.Path, null, CancellationToken.None));
        Assert.Empty(Directory.GetFiles(temp.Path));
    }

    [Fact]
    public async Task Download_NoHash_Throws()
    {
        using var temp = new TempDir();
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1]) });
        var asset = new UpdateAsset("x.AppImage", "https://example.test/x.AppImage", null, null);
        await Assert.ThrowsAsync<InvalidDataException>(() => new UpdateChecker(new HttpClient(handler)).DownloadAsync(asset, temp.Path, null, CancellationToken.None));
        Assert.Empty(handler.Requests); // ni siquiera se descarga
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task Check_HttpError_ReturnsNull(HttpStatusCode status)
    {
        var http = new HttpClient(new FakeHandler(_ => new HttpResponseMessage(status)));
        Assert.Null(await new UpdateChecker(http).CheckAsync(Current, "win-x64", InstallKind.WindowsSetup, CancellationToken.None));
    }

    [Fact]
    public async Task Check_NoNetwork_ReturnsNull()
    {
        var http = new HttpClient(new FakeHandler(_ => throw new HttpRequestException("sin red")));
        Assert.Null(await new UpdateChecker(http).CheckAsync(Current, "win-x64", InstallKind.WindowsSetup, CancellationToken.None));
    }

    [Fact]
    public async Task Check_Ok_UsesGitHubApi()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "github-release.json"));
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        var info = await new UpdateChecker(new HttpClient(handler)).CheckAsync(Current, "win-x64", InstallKind.WindowsSetup, CancellationToken.None);
        Assert.True(info!.Available);
        Assert.Equal(UpdateChecker.LatestUrl, handler.Requests.Single());
    }

    [Theory]
    [InlineData("/opt/ab-av1-gui/", null, null, false, false, false, InstallKind.Managed)]
    [InlineData("/Applications/AB-AV1 GUI.app/Contents/MacOS/", null, null, false, false, false, InstallKind.Managed)]
    [InlineData("/tmp/.mount_abc/usr/bin/", "/home/u/AB-AV1-GUI.AppImage", "/tmp/.mount_abc", false, false, false, InstallKind.AppImage)]
    // APPIMAGE heredado de otro AppImage que abrió la app (un lanzador, un IDE): ese archivo ajeno no se toca.
    [InlineData("/opt/ab-av1-gui/", "/home/u/Otro.AppImage", "/tmp/.mount_xyz", false, false, false, InstallKind.Managed)]
    [InlineData("/home/u/Downloads/AB-AV1-GUI/", null, null, false, false, true, InstallKind.Portable)]
    // Sin la marca del .tar.gz (p. ej. archivos sueltos en ~/Downloads): la carpeta nunca se sustituye.
    [InlineData("/home/u/Downloads/", null, null, false, false, false, InstallKind.Managed)]
    [InlineData(@"C:\Users\u\AppData\Local\Programs\AB-AV1 GUI\", null, null, true, true, false, InstallKind.WindowsSetup)]
    [InlineData(@"C:\Portable\AB-AV1 GUI\", null, null, true, false, false, InstallKind.Managed)]
    public void Detect_InstallKind(string dir, string? appImage, string? appImageDir, bool windows, bool setupRecord, bool marker, InstallKind expected) =>
        Assert.Equal(expected, InstallKinds.Detect(dir, appImage, appImageDir, windows, setupRecord, marker));

    [Fact]
    public void IsDue_After24h()
    {
        var now = DateTimeOffset.Parse("2026-12-01T10:00:00Z");
        Assert.True(UpdateChecker.IsDue(null, now));
        Assert.False(UpdateChecker.IsDue(now.AddHours(-23), now));
        Assert.True(UpdateChecker.IsDue(now.AddHours(-24), now));
    }
}
