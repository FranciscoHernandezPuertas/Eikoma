using AbAv1Gui.Core.Persistence;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Tests;

public class AtomicJsonStoreTests
{
    private static string NewPath() =>
        Path.Combine(Directory.CreateTempSubdirectory("abav1-store-").FullName, "settings.json");

    private static AppSettings WithPreset(int preset) => new() { Profile = new EncodeProfile(Preset: preset) };

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var store = new AtomicJsonStore<AppSettings>(NewPath());
        store.Save(WithPreset(6));
        Assert.Equal(6, store.Load(() => new AppSettings()).Profile.Preset);
    }

    [Fact]
    public void Load_FallsBackToBak_WhenMainCorrupt()
    {
        var path = NewPath();
        var store = new AtomicJsonStore<AppSettings>(path);
        store.Save(WithPreset(4));
        store.Save(WithPreset(5));
        File.WriteAllText(path, "{{{");
        Assert.Equal(4, store.Load(() => new AppSettings()).Profile.Preset);
    }

    [Fact]
    public void Load_UsesFallback_WhenNothingExists()
    {
        var store = new AtomicJsonStore<AppSettings>(NewPath());
        Assert.Equal(7, store.Load(() => WithPreset(7)).Profile.Preset);
    }
}
