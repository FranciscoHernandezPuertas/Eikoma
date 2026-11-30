using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Textos de Assets/i18n/{es,en}.json (claves planas). Las vistas enlazan a entradas observables
/// (patrón de Vine Orb) para que el cambio de idioma se vea sin recrear la ventana.
/// </summary>
public sealed class Localizer
{
    public static Localizer Instance { get; } = new();

    private readonly Dictionary<string, LocalizerEntry> _entries = new(StringComparer.Ordinal);
    private Dictionary<string, string> _strings = new();

    public string Language { get; private set; } = "";
    public event Action? LanguageChanged;

    public string this[string key] => _strings.TryGetValue(key, out var value) ? value : key;

    public void SetLanguage(string code)
    {
        code = code is "en" ? "en" : "es";
        _strings = Load(code);
        Language = code;
        foreach (var entry in _entries.Values) entry.Refresh();
        LanguageChanged?.Invoke();
    }

    /// <summary>"clave|arg1|arg2" → plantilla traducida con {0},{1}. Lo que no es una clave conocida se devuelve tal cual.</summary>
    public string Translate(string? keyWithArgs)
    {
        if (string.IsNullOrEmpty(keyWithArgs)) return "";
        var parts = keyWithArgs.Split('|');
        if (!_strings.TryGetValue(parts[0], out var template)) return keyWithArgs;
        return parts.Length == 1 ? template : string.Format(CultureInfo.InvariantCulture, template, parts[1..]);
    }

    public LocalizerEntry GetEntry(string key)
    {
        if (!_entries.TryGetValue(key, out var entry)) _entries[key] = entry = new LocalizerEntry(this, key);
        return entry;
    }

    public static IReadOnlyList<string> Keys(string code) => Load(code).Keys.ToList();

    private static Dictionary<string, string> Load(string code)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "i18n", code + ".json");
        return File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new()
            : new();
    }
}

public sealed class LocalizerEntry(Localizer owner, string key) : INotifyPropertyChanged
{
    public string Key { get; } = key;
    public string Value => owner[Key];
    public event PropertyChangedEventHandler? PropertyChanged;
    internal void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
}
