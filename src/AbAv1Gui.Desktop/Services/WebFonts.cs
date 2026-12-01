// Copia de VineOrb.Desktop/Services/WebFonts.cs (Vine Orb), con la caché en la carpeta de datos de AB-AV1 GUI. Cambio: una caché que falla se borra para volver a descargarla.
using System.Collections.Concurrent;
using Avalonia.Media;
using Avalonia.Media.Fonts;
using Avalonia.Threading;
using AbAv1Gui.Desktop.Themes;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Equivalente de <c>ensureFontLoaded()</c> (js/fontCatalog.js): las fuentes Google del
/// catálogo se descargan bajo demanda, se guardan en caché/fonts/&lt;id&gt; y se registran
/// en una colección propia de Avalonia («fonts:VineWeb»). Sin red se usa la caché; sin
/// caché, la pila del sistema (el usuario nunca se queda sin texto).
/// </summary>
public static class WebFonts
{
    private const string CollectionKey = "fonts:VineWeb";
    private const long MaxFileBytes = 24L * 1024 * 1024; // las CJK completas rondan 5–9 MB por peso
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(40) };
    private static readonly ConcurrentDictionary<string, Task<bool>> Pending = new();
    private static readonly ConcurrentDictionary<string, byte> Loaded = new();
    private static readonly SemaphoreSlim Downloads = new(3, 3); // como mucho 3 descargas a la vez
    private static VineFontCollection? _collection;

    private sealed class VineFontCollection : FontCollectionBase
    {
        public override Uri Key { get; } = new(CollectionKey);
    }

    /// <summary>Se emite en el hilo de UI cuando una fuente queda registrada.</summary>
    public static event Action<string>? FontLoaded;

    public static bool IsLoaded(string? fontId) => fontId is not null && Loaded.ContainsKey(fontId);

    /// <summary>Familia Avalonia de la fuente descargada, o null si aún no está registrada.</summary>
    public static string? FamilyFor(FontSpec spec) =>
        Loaded.ContainsKey(spec.Id) ? $"{CollectionKey}#{spec.Family}" : null;

    /// <summary>Pide la fuente si es de Google y no está cargada; deduplicado por id.</summary>
    public static Task<bool> EnsureLoadedAsync(string? fontId)
    {
        var spec = FontCatalogService.GetInfo(fontId);
        if (spec.Source != "google" || !FontCatalogService.IsGoogleCssUrl(spec.Href)) return Task.FromResult(false);
        if (Loaded.ContainsKey(spec.Id)) return Task.FromResult(true);
        return Pending.GetOrAdd(spec.Id, _ => Task.Run(() => LoadAsync(spec)));
    }

    /// <summary>Olvida el intento: sin tarea pendiente y sin la caché que lo hizo fallar (cambio respecto a Vine Orb).</summary>
    private static void Forget(string id, string dir)
    {
        Pending.TryRemove(id, out _);
        try { if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private static async Task<bool> LoadAsync(FontSpec spec)
    {
        var dir = Path.Combine(AppPaths.DataDir, "fonts", spec.Id);
        try
        {
            if (!Directory.Exists(dir) || Directory.GetFiles(dir, "*.ttf").Length == 0)
                await DownloadAsync(spec, dir).ConfigureAwait(false);

            var payloads = Directory.GetFiles(dir, "*.ttf").Select(File.ReadAllBytes)
                .Where(b => FontCatalogService.LooksLikeFontFile(b)).ToList();
            if (payloads.Count == 0) throw new InvalidDataException("sin ficheros de fuente");

            var added = await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (_collection is null)
                {
                    _collection = new VineFontCollection();
                    FontManager.Current.AddFontCollection(_collection);
                }
                // El MemoryStream no se libera: Avalonia puede leer la tabla de glifos más tarde.
                var count = payloads.Count(bytes => _collection.TryAddGlyphTypeface(new MemoryStream(bytes, writable: false), out _));
                if (count > 0)
                {
                    Loaded[spec.Id] = 1;
                    FontLoaded?.Invoke(spec.Id);
                }
                return count > 0;
            });
            if (!added) Forget(spec.Id, dir);
            return added;
        }
        catch (Exception)
        {
            // Sin red, caché corrupta o fuente que Avalonia rechaza: la fuente es solo decoración. Se borra la
            // caché y se reintenta en la próxima petición; mientras, fuente del sistema.
            Forget(spec.Id, dir);
            return false;
        }
    }

    private static async Task DownloadAsync(FontSpec spec, string dir)
    {
        await Downloads.WaitAsync().ConfigureAwait(false);
        var tmp = dir + ".tmp-" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            // Sin User-Agent de navegador, css2 responde con TTF (Avalonia no lee WOFF2).
            var css = await Http.GetStringAsync(spec.Href).ConfigureAwait(false);
            var urls = FontCatalogService.ParseFontFileUrls(css);
            if (urls.Count == 0) throw new InvalidDataException("hoja css2 sin ficheros");

            Directory.CreateDirectory(tmp);
            for (var i = 0; i < urls.Count; i++)
            {
                using var response = await Http.GetAsync(urls[i], HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentLength > MaxFileBytes) throw new InvalidDataException("fuente demasiado grande");
                await using var source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                int read;
                while ((read = await source.ReadAsync(chunk).ConfigureAwait(false)) > 0)
                {
                    buffer.Write(chunk, 0, read);
                    if (buffer.Length > MaxFileBytes) throw new InvalidDataException("fuente demasiado grande");
                }
                if (!FontCatalogService.LooksLikeFontFile(buffer.GetBuffer().AsSpan(0, (int)buffer.Length)))
                    throw new InvalidDataException("respuesta que no es una fuente");
                await File.WriteAllBytesAsync(Path.Combine(tmp, $"{i:00}.ttf"), buffer.ToArray()).ConfigureAwait(false);
            }

            // Se publica la carpeta completa de una vez: nunca queda una caché a medias.
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            Directory.Move(tmp, dir);
        }
        finally
        {
            Downloads.Release();
            if (Directory.Exists(tmp)) Directory.Delete(tmp, recursive: true);
        }
    }
}
