namespace AbAv1Gui.Tests;

public class SmokeTests
{
    [Fact]
    public void CoreAssemblyLoads() =>
        Assert.Equal("AbAv1Gui.Core", typeof(AbAv1Gui.Core.Settings.AppSettings).Assembly.GetName().Name);
}
