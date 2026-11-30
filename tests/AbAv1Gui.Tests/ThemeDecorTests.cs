using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.Themes;
using Avalonia.Controls;
using Avalonia.Media;

namespace AbAv1Gui.Tests;

public class ThemeDecorTests
{
    /// <summary>DynamicResource de las capas (MainWindow 193–672) y estilos (App.axaml 893–2123) de Vine Orb, salvo los 4 base.</summary>
    private static readonly string[] UsedResources = ["VineAtlasGoldBrush","VineAtlasGoldLineBrush","VineAtlasGoldTextBrush","VineAtlasInkBrush","VineAtlasLineBrush","VineAtlasParchmentBrush","VineAtlasRuleBrush","VineAtlasStarBrush","VineAtlasStoneBrush","VineBlueHourBandBrush","VineBlueHourBubbleBrush","VineBlueHourCardShadow","VineBlueHourCardShadowHover","VineBlueHourCyan1Brush","VineBlueHourCyan2Brush","VineBlueHourCyan3Brush","VineBlueHourCyanPlateBrush","VineBlueHourEdgeBrush","VineBlueHourFieldBrush","VineBlueHourGlassBrush","VineBlueHourGlow","VineBlueHourGlowBrush","VineBlueHourGlowSoft","VineBlueHourHoverBrush","VineBlueHourIceBrush","VineBlueHourIcePlateBrush","VineBlueHourInkBrush","VineBlueHourLineBrush","VineBlueHourNavPlateBrush","VineBlueHourPinkBrush","VineBlueHourPopupBrush","VineBlueHourRuleBrush","VineBlueHourTriToneBrush","VineBlueHourUnderlineBrush","VineHeadingFontFamily","VineHeadingFontStretch","VinePhantomDotsBrush","VinePhantomInkLineBrush","VinePhantomRayBrush","VinePhantomSlabBrush","VinePhantomStripeBrush","VineSignalCardShadow","VineSignalCardShadowHover","VineSignalCreamBrush","VineSignalEdgeBrush","VineSignalFieldBrush","VineSignalFogBrush","VineSignalFogFloorBrush","VineSignalFogLightBrush","VineSignalHoverBrush","VineSignalInkBrush","VineSignalKeyBrush","VineSignalLitBrush","VineSignalPlateBrush","VineSignalSageBrush","VineSignalSageEdgeBrush","VineSignalScanBrush","VineSignalStripesBrush","VineSignalTicksBrush","VineSignalWoodBrush","VineSkywardCircuitBrush","VineSkywardEnergyBrush","VineSkywardGoldBrush","VineSkywardIslandBrush","VineSkywardLineBrush","VineSkywardPopupBrush","VineSkywardStoneBrush","VineThematicFrameShadow","VineTxCardShadow","VineTxDecorBrush","VineTxDecorFillBrush","VineTxDecorSoftBrush","VineTxDecorWarmBrush","VineTxEdgeBrush","VineTxLineBrush","VineTxPlateBrush","VineTxPopupBrush","VineTxProgressBrush","VineTxRuleBrush","VineTxSparkBrush","VineTxWarmBrush","VineTxWellBrush","VineWildsAmberBrush","VineWildsContourBrush","VineWildsLineBrush","VineWildsNodeBrush","VineWildsPanelBrush","VineWildsPanelEdgeBrush","VineWildsPanelTextBrush","VineWildsSandBrush","VineWildsSlateBrush","VineWildsSlateTextBrush"];

    private static DecorInputs Inputs(VineTheme theme, string style = "subtle", string font = "minimal")
    {
        var primary = VineThemes.ParseColor(theme.Primary);
        return new DecorInputs(new SolidColorBrush(VineThemes.ParseColor(theme.CardBackground)),
            new SolidColorBrush(VineThemes.ParseColor(theme.Border)),
            new SolidColorBrush(Color.FromArgb(0x2E, primary.R, primary.G, primary.B)), primary, "Inter", style, font);
    }

    private static (ResourceDictionary Resources, IReadOnlyDictionary<string, bool> Classes) Apply(VineTheme theme, string style = "subtle")
    {
        var resources = new ResourceDictionary();
        return (resources, ThemeDecor.Apply(resources, theme, Inputs(theme, style)));
    }

    [Fact]
    public void Phantom_SetsItsClassesAndBrushes()
    {
        var (resources, classes) = Apply(VineThemes.Get(VineThemes.PhantomKey));
        Assert.True(classes["phantom"]);
        Assert.False(classes["phantom-expressive"]);
        Assert.False(classes["thematic-expressive"]);
        Assert.True(resources.ContainsKey("VinePhantomDotsBrush"));
    }

    [Fact]
    public void Expressive_TurnsOnThematicExpressive()
    {
        var (_, classes) = Apply(VineThemes.Get(VineThemes.PhantomKey), "expressive");
        Assert.True(classes["phantom-expressive"]);
        Assert.True(classes["thematic-expressive"]);
    }

    [Fact]
    public void NonThematicTheme_TurnsEveryClassOff()
    {
        var (_, classes) = Apply(VineThemes.Get("dark"), "expressive");
        Assert.Equal(ThemeDecor.WindowClasses.Order(), classes.Keys.Order());
        Assert.All(classes, kv => Assert.False(kv.Value, kv.Key));
    }

    [Fact]
    public void AllThemesModesStyles_ApplyWithoutThrowing_AndDefineUsedResources()
    {
        foreach (var baseTheme in VineThemes.All)
        foreach (var mode in new[] { "native", "light", "dark" })
        foreach (var style in new[] { "subtle", "expressive" })
        {
            var theme = VineThemes.WithMode(baseTheme, mode);
            var (resources, _) = Apply(theme, style);
            var missing = UsedResources.Where(k => !resources.ContainsKey(k)).ToList();
            Assert.True(missing.Count == 0, $"{theme.Key}/{mode}/{style}: faltan {string.Join(", ", missing)}");
        }
    }
}
