using AbAv1Gui.Core.Settings;
using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.ViewModels;

namespace AbAv1Gui.Tests;

public class SettingsViewModelThemeTests
{
    private static (SettingsViewModel Vm, AppSettings S, Func<int> Saves, Func<int> Applies) Make()
    {
        var s = new AppSettings();
        int saves = 0, applies = 0;
        var vm = new SettingsViewModel(s, () => saves++, () => applies++);
        return (vm, s, () => saves, () => applies);
    }

    [Fact]
    public void ThemeGroups_ContainAll68_InCatalogOrder()
    {
        var (vm, _, _, _) = Make();
        var keys = vm.ThemeGroups.SelectMany(g => g.Themes).Select(t => t.Key).Where(k => k != VineThemes.SystemKey).ToList();
        Assert.Equal(VineThemes.All.Select(t => t.Key), keys);
        Assert.Contains(vm.ThemeGroups.SelectMany(g => g.Themes), t => t.Key == VineThemes.SystemKey && t.IsSelected);
    }

    [Fact]
    public void SelectTheme_SavesAndApplies()
    {
        var (vm, s, saves, applies) = Make();
        var phantom = vm.ThemeGroups.SelectMany(g => g.Themes).Single(t => t.Key == VineThemes.PhantomKey);
        vm.SelectThemeCommand.Execute(VineThemes.PhantomKey);
        Assert.True(phantom.IsSelected); // misma instancia: la muestra con el foco no se regenera
        Assert.Equal(VineThemes.PhantomKey, s.Theme);
        Assert.Equal(1, saves());
        Assert.Equal(1, applies());
        Assert.Single(vm.ThemeGroups.SelectMany(g => g.Themes), t => t.IsSelected);
        Assert.True(vm.ThemeGroups.SelectMany(g => g.Themes).Single(t => t.IsSelected).Key == VineThemes.PhantomKey);

        vm.SelectThemeCommand.Execute(VineThemes.PhantomKey);
        Assert.Equal(1, applies()); // el mismo tema no se vuelve a aplicar
    }

    [Fact]
    public void ThematicStyle_Saved()
    {
        var (vm, s, saves, applies) = Make();
        vm.SelectedThematicStyle = vm.ThematicStyles.Single(c => c.Value == "expressive");
        vm.SelectedThematicFont = vm.ThematicFonts.Single(c => c.Value == "full");
        Assert.Equal("expressive", s.ThematicStyle);
        Assert.Equal("full", s.ThematicFont);
        Assert.Equal(2, saves());
        Assert.Equal(2, applies());
    }
}
