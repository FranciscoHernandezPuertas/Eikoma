using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using SukiUI;
using SukiUI.Models;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Paletas de Vine Orb (hito 1: sin decoración). Mismos recursos Vine*Brush y mismas fórmulas
/// que ThemeService.Apply de Vine Orb, sin cristal, OLED, daltonismo ni fuentes.
/// </summary>
public sealed class ThemeService
{
    public VineTheme? Current { get; private set; }

    public static bool SystemPrefersDark() =>
        Application.Current?.PlatformSettings?.GetColorValues().ThemeVariant == Avalonia.Platform.PlatformThemeVariant.Dark;

    public void Apply(string themeKey, string mode)
    {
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
