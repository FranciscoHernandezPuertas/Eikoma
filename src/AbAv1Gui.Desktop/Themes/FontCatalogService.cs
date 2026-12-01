

namespace AbAv1Gui.Desktop.Themes;

/// <summary>
/// Acceso al catálogo de tipografías generado desde <c>js/fontCatalog.js</c>.
/// La app de escritorio aplica la fuente si está instalada en el sistema;
/// si no, cae a la pila por defecto (documentado en FEATURE_MATRIX).
/// </summary>
public static class FontCatalogService
{
    public static IReadOnlyList<FontGroupSpec> Groups => FontsData.Groups;
    public const string DefaultId = FontsData.DefaultFontId;
    public const string FallbackStack = FontsData.FallbackStack;

    private static readonly Dictionary<string, FontSpec> ById =
        FontsData.Groups.SelectMany(g => g.Fonts).GroupBy(f => f.Id).ToDictionary(g => g.Key, g => g.First());

    /// <summary>Paridad con <c>normalizeAppFontId()</c> (js/fontCatalog.js:280-282).</summary>
    public static string NormalizeId(string? fontId) => fontId is not null && ById.ContainsKey(fontId) ? fontId : DefaultId;

    public static FontSpec GetInfo(string? fontId) => ById[NormalizeId(fontId)];
    public static string GetStack(string? fontId) => GetInfo(fontId).Stack;
    public static string GetLabel(string? fontId) => GetInfo(fontId).Label;

    public static FontGroupSpec? GetGroup(string groupId) => Groups.FirstOrDefault(g => g.Id == groupId);
    public static IReadOnlyList<FontSpec> GetFontsForGroup(string groupId) => GetGroup(groupId)?.Fonts ?? Array.Empty<FontSpec>();

    /// <summary>¿Es la hoja css2 de Google Fonts que genera el catálogo (<c>buildGoogleFontHref</c>)?</summary>
    public static bool IsGoogleCssUrl(string? href) =>
        Uri.TryCreate(href, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps && uri.Host == "fonts.googleapis.com" && uri.AbsolutePath == "/css2";

    private static readonly System.Text.RegularExpressions.Regex FontUrlRegex =
        new(@"url\((https://fonts\.gstatic\.com/[A-Za-z0-9/_\-.]+\.(?:ttf|otf))\)", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    /// <summary>
    /// Ficheros de una hoja css2 (pedida sin User-Agent de navegador, Google sirve TTF).
    /// Solo acepta https://fonts.gstatic.com y un máximo de 12 ficheros: la hoja viene
    /// de la red y nunca debe poder redirigir la descarga a otro host.
    /// </summary>
    public static IReadOnlyList<string> ParseFontFileUrls(string? css) =>
        string.IsNullOrEmpty(css) ? Array.Empty<string>()
        : FontUrlRegex.Matches(css).Select(m => m.Groups[1].Value).Distinct(StringComparer.Ordinal).Take(12).ToList();

    /// <summary>Cabecera sfnt: TrueType (00010000 o «true»), OpenType CFF («OTTO») o colección («ttcf»).</summary>
    public static bool LooksLikeFontFile(ReadOnlySpan<byte> data) =>
        data.Length >= 12 && (data[..4].SequenceEqual(new byte[] { 0, 1, 0, 0 })
            || data[..4].SequenceEqual("OTTO"u8) || data[..4].SequenceEqual("true"u8) || data[..4].SequenceEqual("ttcf"u8));

    public static IReadOnlyList<FontSpec> Search(string query)
    {
        var q = (query ?? "").Trim().ToLowerInvariant();
        if (q.Length == 0) return Array.Empty<FontSpec>();
        return ById.Values
            .Where(f => (f.Label + " " + f.Family + " " + string.Join(' ', f.Tags)).ToLowerInvariant().Contains(q))
            .Take(30)
            .ToList();
    }
}
