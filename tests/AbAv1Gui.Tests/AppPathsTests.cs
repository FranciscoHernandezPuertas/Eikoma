using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

/// <summary>Cambio de nombre a Eikoma: la carpeta de datos de AB-AV1 GUI se conserva.</summary>
public class AppPathsTests
{
    [Fact]
    public void MigrateLegacy_MovesOldFolder_WhenNewMissing()
    {
        using var temp = new TempDir();
        var legacy = Path.Combine(temp.Path, "AB-AV1-GUI");
        var dir = Path.Combine(temp.Path, "Eikoma");
        Directory.CreateDirectory(legacy);
        File.WriteAllText(Path.Combine(legacy, "queue.json"), "cola");

        Assert.Equal(dir, AppPaths.MigrateLegacy(dir, legacy));
        Assert.Equal("cola", File.ReadAllText(Path.Combine(dir, "queue.json")));
        Assert.False(Directory.Exists(legacy));
    }

    [Fact]
    public void MigrateLegacy_KeepsBoth_WhenNewExists()
    {
        using var temp = new TempDir();
        var legacy = Directory.CreateDirectory(Path.Combine(temp.Path, "AB-AV1-GUI")).FullName;
        var dir = Directory.CreateDirectory(Path.Combine(temp.Path, "Eikoma")).FullName;
        File.WriteAllText(Path.Combine(dir, "settings.json"), "nuevo");

        AppPaths.MigrateLegacy(dir, legacy);
        Assert.Equal("nuevo", File.ReadAllText(Path.Combine(dir, "settings.json")));
        Assert.True(Directory.Exists(legacy)); // nunca se mezclan ni se pisan
    }
}
