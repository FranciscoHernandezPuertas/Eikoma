using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace AbAv1Gui.Core.Updates;

/// <summary>Cómo se instaló la app: decide qué asset se descarga y cómo se sustituye.</summary>
public enum InstallKind
{
    /// <summary>Setup.exe propio (Windows): se actualiza con /UPDATE.</summary>
    WindowsSetup,
    /// <summary>AppImage (Linux): se sustituye el propio archivo.</summary>
    AppImage,
    /// <summary>.tar.gz descomprimido por el usuario (Linux y macOS): su carpeta trae <see cref="InstallKinds.PortableMarker"/>.</summary>
    Portable,
    /// <summary>.deb, .rpm, .dmg o .zip suelto: la app no se toca; se abre la página de la release.</summary>
    Managed,
}

public static class InstallKinds
{
    /// <summary>
    /// Archivo vacío que solo trae el .tar.gz portable (dentro de su carpeta raíz AB-AV1-GUI/). Sin él la carpeta
    /// de la app nunca se sustituye: podría ser /opt, un .app o una carpeta con archivos del usuario.
    /// </summary>
    public const string PortableMarker = ".abav1gui-portable";

    /// <param name="appDir">Carpeta del ejecutable.</param>
    /// <param name="appImage">APPIMAGE, del runtime del AppImage.</param>
    /// <param name="appImageDir">APPDIR, del mismo runtime. Ambas se heredan a los procesos hijos: solo cuentan si
    /// la app corre dentro de APPDIR (si no, el AppImage es de otro programa que la abrió).</param>
    /// <param name="hasSetupRecord">Windows: existe el registro de instalación del Setup.</param>
    public static InstallKind Detect(string appDir, string? appImage, string? appImageDir, bool isWindows, bool hasSetupRecord, bool hasPortableMarker)
    {
        if (isWindows) return hasSetupRecord ? InstallKind.WindowsSetup : InstallKind.Managed;
        if (!string.IsNullOrEmpty(appImage) && !string.IsNullOrEmpty(appImageDir)
            && appDir.StartsWith(appImageDir.TrimEnd('/') + "/", StringComparison.Ordinal))
            return InstallKind.AppImage;
        return hasPortableMarker ? InstallKind.Portable : InstallKind.Managed;
    }
}

/// <param name="Sha256">SHA-256 del campo digest de GitHub; si falta, se lee de <paramref name="Sha256Url"/>.</param>
public sealed record UpdateAsset(string Name, string Url, string? Sha256, string? Sha256Url);

/// <param name="Asset">Null con <see cref="InstallKind.Managed"/>: solo se abre <paramref name="PageUrl"/>.</param>
public sealed record UpdateInfo(Version Latest, string Tag, string PageUrl, UpdateAsset? Asset, bool Available);

/// <summary>Última release de GitHub: comprobación, elección del asset y descarga verificada por SHA-256.</summary>
public sealed class UpdateChecker(HttpClient http)
{
    public const string LatestUrl = "https://api.github.com/repos/FranciscoHernandezPuertas/AB-AV1-GUI/releases/latest";

    public TimeSpan IdleTimeout { get; init; } = TimeSpan.FromSeconds(60);

    public static bool IsDue(DateTimeOffset? last, DateTimeOffset now) => last is null || now - last.Value >= TimeSpan.FromHours(24);

    /// <summary>Null si no hay red, la API falla o limita (403/429) o la respuesta no se entiende: la app sigue igual.</summary>
    public async Task<UpdateInfo?> CheckAsync(Version current, string rid, InstallKind kind, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestUrl);
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("AB-AV1-GUI", current.ToString(3)));
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var response = await http.SendAsync(request, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            return Parse(doc.RootElement, current, rid, kind);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException
                                       || (ex is TaskCanceledException && !ct.IsCancellationRequested))
        {
            return null;
        }
    }

    public static UpdateInfo Parse(JsonElement release, Version current, string rid, InstallKind kind)
    {
        var tag = release.GetProperty("tag_name").GetString() ?? "";
        var page = release.GetProperty("html_url").GetString() ?? "";
        var stable = !Flag(release, "draft") && !Flag(release, "prerelease");
        // Solo vX.Y.Z: un sufijo (-beta, nightly…) nunca se ofrece.
        if (!stable || !tag.StartsWith('v') || tag.Contains('-') || !Version.TryParse(tag[1..], out var latest) || latest.Build < 0)
            return new UpdateInfo(current, tag, page, null, false);
        var newer = latest > current;

        if (kind == InstallKind.Managed) return new UpdateInfo(latest, tag, page, null, newer);

        var suffix = kind switch
        {
            InstallKind.WindowsSetup => "-Setup.exe",
            InstallKind.AppImage => ".AppImage",
            _ => ".tar.gz",
        };
        var wanted = $"AB-AV1-GUI-{rid}-{tag}{suffix}";
        var assets = release.GetProperty("assets").EnumerateArray().ToList();
        var asset = assets.FirstOrDefault(a => a.GetProperty("name").GetString() == wanted);
        if (asset.ValueKind == JsonValueKind.Undefined) return new UpdateInfo(latest, tag, page, null, false);

        var digest = asset.TryGetProperty("digest", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
        var sha = digest is not null && digest.StartsWith("sha256:", StringComparison.Ordinal) ? digest["sha256:".Length..].ToLowerInvariant() : null;
        var sidecar = assets.FirstOrDefault(a => a.GetProperty("name").GetString() == wanted + ".sha256");
        var sidecarUrl = sidecar.ValueKind == JsonValueKind.Undefined ? null : sidecar.GetProperty("browser_download_url").GetString();
        return new UpdateInfo(latest, tag, page, new UpdateAsset(wanted, asset.GetProperty("browser_download_url").GetString()!, sha, sidecarUrl), newer);
    }

    /// <summary>Descarga a <paramref name="dir"/> y comprueba el SHA-256. Sin checksum, o si no cuadra, borra y lanza InvalidDataException.</summary>
    public async Task<string> DownloadAsync(UpdateAsset asset, string dir, IProgress<double>? progress, CancellationToken ct)
    {
        var expected = asset.Sha256 ?? (asset.Sha256Url is { } url ? await ReadSidecarAsync(url, ct).ConfigureAwait(false) : null);
        if (expected is null || expected.Length != 64) throw new InvalidDataException($"{asset.Name}: la release no publica su SHA-256.");

        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, asset.Name);
        try
        {
            using (var response = await http.GetAsync(asset.Url, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength;
                await using var source = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await using var target = File.Create(path);
                var buffer = new byte[81920];
                long done = 0;
                int read;
                // HttpClient.Timeout no cubre el cuerpo: sin datos durante IdleTimeout, se aborta.
                using var idle = CancellationTokenSource.CreateLinkedTokenSource(ct);
                while (true)
                {
                    idle.CancelAfter(IdleTimeout);
                    try { read = await source.ReadAsync(buffer, idle.Token).ConfigureAwait(false); }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                    {
                        throw new TimeoutException($"{asset.Name}: la descarga lleva {IdleTimeout.TotalSeconds:0} s sin recibir datos.");
                    }
                    if (read == 0) break;
                    await target.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    done += read;
                    if (total > 0) progress?.Report((double)done / total.Value);
                }
            }
            string actual;
            await using (var file = File.OpenRead(path))
                actual = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct).ConfigureAwait(false));
            if (actual != expected) throw new InvalidDataException($"{asset.Name}: el SHA-256 no coincide con el publicado.");
            return path;
        }
        catch
        {
            try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    private async Task<string?> ReadSidecarAsync(string url, CancellationToken ct)
    {
        var text = await http.GetStringAsync(url, ct).ConfigureAwait(false);
        return text.Split((char[])[' ', '\t', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.ToLowerInvariant();
    }

    private static bool Flag(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
}
