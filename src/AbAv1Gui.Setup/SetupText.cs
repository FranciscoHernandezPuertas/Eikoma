using System.Globalization;
using System.Text.Json;
using AbAv1Gui.Setup.Engine;

namespace AbAv1Gui.Setup;

/// <summary>
/// Textos del instalador: mismo formato que el i18n de la app (un JSON por
/// idioma, <c>{{var}}</c>) y los mismos 6 idiomas. Catálogos plano por clave,
/// incrustados en el ejecutable; si falta una clave se usa el inglés.
/// </summary>
public sealed class SetupText
{
    private readonly Dictionary<string, string> _strings;
    private readonly Dictionary<string, string> _fallback;

    private SetupText(string language, Dictionary<string, string> strings, Dictionary<string, string> fallback)
    {
        Language = language;
        _strings = strings;
        _fallback = fallback;
    }

    public string Language { get; }

    /// <summary>Indexador para bindings: <c>{Binding T[welcomeTitle]}</c>.</summary>
    public string this[string key] => _strings.GetValueOrDefault(key) ?? _fallback.GetValueOrDefault(key) ?? key;

    public string Format(string key, params (string Name, object? Value)[] values)
    {
        var text = this[key];
        foreach (var (name, value) in values)
            text = text.Replace("{{" + name + "}}", Convert.ToString(value, CultureInfo.CurrentCulture), StringComparison.Ordinal);
        return text;
    }

    public static string DetectLanguage() =>
        SetupCommandLine.Languages.FirstOrDefault(l => l == CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? "en";

    public static SetupText Load(string language) => new(language, Read(language), Read("en"));

    public static Dictionary<string, string> Read(string language)
    {
        using var stream = typeof(SetupText).Assembly.GetManifestResourceStream($"i18n.{language}.json")
                           ?? throw new InvalidOperationException($"Falta el catálogo de idioma {language}.");
        using var document = JsonDocument.Parse(stream);
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? "");
    }
}
