using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Tests;

public class SettingsTests
{
    [Fact]
    public void Defaults_MatchAbAv1()
    {
        var p = new EncodeProfile();
        Assert.Equal(95, p.MinVmaf);
        Assert.Equal(80, p.MaxEncodedPercent);
        Assert.Equal(8, p.Preset);
        Assert.Equal(3, p.VmafFloorDelta);
        Assert.False(new AppSettings().TrashOriginals);
    }

    [Fact]
    public void Defaults_AreCpu()
    {
        var p = new EncodeProfile();
        Assert.Equal(EncodeMode.Av1Cpu, p.Mode);
        Assert.Equal(DecodeMode.Cpu, p.Decode);
        Assert.Equal("{name}.{codec}-VMAF{vmaf}-Q{qp}.mkv", new AppSettings().OutputTemplateGpu);
    }

    [Fact]
    public void Defaults_ThematicSubtleMinimal()
    {
        var s = new AppSettings();
        Assert.Equal("subtle", s.ThematicStyle);
        Assert.Equal("minimal", s.ThematicFont);
    }

    [Fact]
    public void Normalize_FixesUnknownValues()
    {
        var bad = new AppSettings { ThematicStyle = "x", ThematicFont = "y", ThemeMode = "z", Language = "fr" };
        bad.Normalize();
        Assert.Equal(("subtle", "minimal", "native", "es"), (bad.ThematicStyle, bad.ThematicFont, bad.ThemeMode, bad.Language));
        var good = new AppSettings { ThematicStyle = "expressive", ThematicFont = "full", ThemeMode = "dark", Language = "en" };
        good.Normalize();
        Assert.Equal(("expressive", "full", "dark", "en"), (good.ThematicStyle, good.ThematicFont, good.ThemeMode, good.Language));
    }
}
