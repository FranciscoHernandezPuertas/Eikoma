using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.Themes;

namespace AbAv1Gui.Tests;

public class ThemeDataTests
{
    /// <summary>Ids de fuente de ThemeService.ThematicFontId de Vine Orb.</summary>
    public static readonly string[] ThematicFontIds = ["baloo-2","barlow","bebas-neue","bodoni-moda","bungee","chakra-petch","cinzel","cormorant-garamond","crimson-pro","exo-2","fraunces","fredoka","ibm-plex-mono","inter","jost","kaisei-decol","libre-baskerville","lora","m-plus-rounded-1c","marcellus-sc","merriweather","nunito","outfit","oxanium","philosopher","playfair-display","prata","quantico","rajdhani","silkscreen","sora","source-sans-3","source-serif-4","space-grotesk","tiny5","urbanist","work-sans","zen-maru-gothic"];

    [Fact]
    public void EveryThematicFontId_IsInCatalog_AndGoogleCss()
    {
        foreach (var id in ThematicFontIds)
        {
            Assert.Equal(id, FontCatalogService.NormalizeId(id));
            Assert.True(FontCatalogService.IsGoogleCssUrl(FontCatalogService.GetInfo(id).Href), id);
        }
    }

    [Fact]
    public void Scenes_ExistForEveryThematicTheme()
    {
        foreach (var theme in VineThemes.All.Where(t => VineThemes.IsThematic(t.Key)))
            Assert.True(ThematicScenes.For(theme.Key) is not null, theme.Key);
    }

    [Fact]
    public void Frame_Midway_ReturnsPieces() =>
        Assert.NotEmpty(ThematicScenes.Frame(ThematicScenes.For(VineThemes.PhantomKey)!, 0.5, 800, 600));

    [Theory]
    [InlineData(null)]
    [InlineData("system")]
    [InlineData("no-existe")]
    public async Task EnsureLoaded_InvalidOrUnknownId_ReturnsFalse(string? id) =>
        Assert.False(await WebFonts.EnsureLoadedAsync(id));
}
