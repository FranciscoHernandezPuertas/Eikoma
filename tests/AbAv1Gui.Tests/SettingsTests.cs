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
}
