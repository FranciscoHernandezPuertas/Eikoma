using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

public class ThemeAndI18nTests
{
    [Fact]
    public void VineThemes_Has68_And44Alternates()
    {
        Assert.Equal(68, VineThemes.All.Length);
        Assert.Equal(44, VineThemes.Alternates.Count);
    }

    [Fact]
    public void ParseColor_RRGGBBAA_IsCssOrder()
    {
        var c = VineThemes.ParseColor("#ffffff19");
        Assert.Equal((0x19, 0xFF, 0xFF, 0xFF), (c.A, c.R, c.G, c.B));
    }

    [Fact]
    public void WithMode_Light_OnDarkThematic_ReturnsAlternate()
    {
        var phantom = VineThemes.Get(VineThemes.PhantomKey);
        Assert.True(phantom.IsDark);
        var light = VineThemes.WithMode(phantom, "light");
        Assert.False(light.IsDark);
        Assert.True(VineThemes.IsAlternate(light));
    }

    [Fact]
    public void I18n_EsAndEn_HaveSameKeys() =>
        Assert.Equal(Localizer.Keys("es").Order(), Localizer.Keys("en").Order());

    [Fact]
    public void I18n_HasNameForEveryThemeAndGroup()
    {
        foreach (var lang in new[] { "es", "en" })
        {
            var keys = Localizer.Keys(lang).ToHashSet();
            Assert.All(VineThemes.All, t => Assert.Contains($"theme.{t.Key}", keys));
            Assert.All(VineThemes.All.Select(t => t.Group).Distinct(), g => Assert.Contains($"themeGroup.{g}", keys));
        }
    }

    [Fact]
    public void Translate_FormatsReasonArgs_AndPassesRawLinesThrough()
    {
        var loc = new Localizer();
        loc.SetLanguage("es");
        Assert.Equal("Tamaño previsto 139 %: no compensa", loc.Translate("reason.notWorth|139"));
        Assert.Equal("48%, 167 fps, eta 18 seconds", loc.Translate("48%, 167 fps, eta 18 seconds"));
        loc.SetLanguage("en");
        Assert.Equal("Predicted size 139 %: not worth it", loc.Translate("reason.notWorth|139"));
    }

    [Fact]
    public void I18n_HasGpuUnavailableReasonForEveryGpuMode()
    {
        var keys = Localizer.Keys("es").Concat(Localizer.Keys("en")).ToList();
        Assert.Equal(2, keys.Count(k => k == "reason.gpuUnavailable.HevcGpu"));
        Assert.Equal(2, keys.Count(k => k == "reason.gpuUnavailable.Av1Gpu"));
    }
}
