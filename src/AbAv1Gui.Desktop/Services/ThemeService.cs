using AbAv1Gui.Desktop.Themes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using SukiUI;
using SukiUI.Models;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Temas de Vine Orb: paleta (mismos recursos Vine*Brush y fórmulas que ThemeService.Apply de Vine Orb, sin
/// cristal, OLED ni daltonismo) y decoración de los temáticos (<see cref="ThemeDecor"/>), con las clases de
/// ventana que activan sus capas y estilos.
/// </summary>
public sealed class ThemeService
{
    private const string BaseFont = "Inter";
    private IReadOnlyDictionary<string, bool> _classes = ThemeDecor.WindowClasses.ToDictionary(c => c, _ => false);
    private (string Key, string Mode, string Style, string Font)? _last;

    public ThemeService()
    {
        // Ventanas que se abren después (diálogos) heredan las clases del tema vigente.
        Window.WindowOpenedEvent.AddClassHandler<Window>((window, _) => SetClasses(window));
        // La fuente del temático en Expresivo llega descargada después: se repinta si es la del tema vigente.
        WebFonts.FontLoaded += id =>
        {
            if (Current is { } theme && _last is { } last && id == ThemeDecor.ThematicFontId(theme.Key))
                Apply(last.Key, last.Mode, last.Style, last.Font);
        };
    }

    public VineTheme? Current { get; private set; }

    /// <summary>¿Hay una escena de transición para el tema actual? (solo temáticos en Expresivo).</summary>
    public bool ScenesEnabled => _classes.TryGetValue(ThemeDecor.ThematicExpressiveClass, out var on) && on;

    public static bool SystemPrefersDark() =>
        Application.Current?.PlatformSettings?.GetColorValues().ThemeVariant == Avalonia.Platform.PlatformThemeVariant.Dark;

    public void Apply(string themeKey, string mode, string style = "subtle", string fontScope = "minimal")
    {
        _last = (themeKey, mode, style, fontScope);
        var theme = VineThemes.WithMode(VineThemes.Resolve(themeKey, SystemPrefersDark()), mode);
        Current = theme;

        var suki = SukiTheme.GetInstance();
        suki.ChangeBaseTheme(theme.IsDark ? ThemeVariant.Dark : ThemeVariant.Light);
        try
        {
            suki.ChangeColorTheme(new SukiColorTheme(theme.Label,
                VineThemes.ParseColor(theme.Primary), VineThemes.ParseColor(theme.PrimaryVariant)));
        }
        catch (Exception)
        {
            // Color que SukiUI no acepta: se conserva el anterior (nunca rompe el arranque).
        }

        var resources = Application.Current!.Resources;
        var background = VineThemes.ParseColor(theme.Background);
        var primary = VineThemes.ParseColor(theme.Primary);
        var card = VineThemes.ParseColor(theme.CardBackground);
        resources["VineBackgroundBrush"] = new SolidColorBrush(background);
        resources["VineWindowBackgroundBrush"] = new SolidColorBrush(background);
        resources["VineCardBrush"] = new SolidColorBrush(card);
        resources["VineTextBrush"] = new SolidColorBrush(VineThemes.ParseColor(theme.Text));
        resources["VinePrimaryBrush"] = new SolidColorBrush(primary);
        resources["VinePrimarySoftBrush"] = new SolidColorBrush(Color.FromArgb(0x2E, primary.R, primary.G, primary.B));
        resources["VinePrimaryVariantBrush"] = new SolidColorBrush(VineThemes.ParseColor(theme.PrimaryVariant));
        resources["VineHoverBrush"] = new SolidColorBrush(VineThemes.ParseColor(theme.Hover));
        // 78 % tarjeta + 22 % primario, opaco (port de --bg-card-hover).
        resources["VineCardHoverBrush"] = new SolidColorBrush(Color.FromRgb(
            (byte)Math.Round(card.R * 0.78 + primary.R * 0.22),
            (byte)Math.Round(card.G * 0.78 + primary.G * 0.22),
            (byte)Math.Round(card.B * 0.78 + primary.B * 0.22)));
        resources["VineBorderBrush"] = new SolidColorBrush(VineThemes.ParseColor(theme.Border));
        resources["VineOnPrimaryBrush"] = new SolidColorBrush(
            VineThemes.IsThematic(theme.Key) && RelativeLuminance(primary) > 0.179 ? background : Colors.White);

        var displayFont = ThemeDecor.ThematicFontId(theme.Key);
        if (style == "expressive" && displayFont is not null) _ = WebFonts.EnsureLoadedAsync(displayFont);
        _classes = ThemeDecor.Apply(resources, theme, new DecorInputs((SolidColorBrush)resources["VineCardBrush"]!,
            (IBrush)resources["VineBorderBrush"]!, (IBrush)resources["VinePrimarySoftBrush"]!, primary, BaseFont, style, fontScope));
        if (Application.Current.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            foreach (var window in desktop.Windows) SetClasses(window);
    }

    private void SetClasses(Window window)
    {
        foreach (var (name, on) in _classes) window.Classes.Set(name, on);
    }

    /// <summary>Con el tema "system", sigue los cambios claro/oscuro del SO.</summary>
    public void WatchSystemTheme(Action onChanged)
    {
        if (Application.Current?.PlatformSettings is not { } platform) return;
        platform.ColorValuesChanged += (_, _) => Dispatcher.UIThread.Post(onChanged);
    }

    private static double RelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }
}
