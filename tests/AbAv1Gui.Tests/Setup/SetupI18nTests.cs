using System.Text.Json;
using System.Text.RegularExpressions;
using AbAv1Gui.Setup.Engine;
using AbAv1Gui.Setup.Engine.Installation;
using Xunit;

namespace AbAv1Gui.Tests.Setup;

/// <summary>Los 6 catálogos del instalador tienen las mismas claves y variables, y cubren todo lo que usa la UI.</summary>
public partial class SetupI18nTests
{
    private static readonly string SetupDir = Path.Combine(RepoPaths.Root, "src", "AbAv1Gui.Setup");

    private static Dictionary<string, string> Catalog(string language) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(SetupDir, "Assets", "i18n", language + ".json")))!;

    [Fact]
    public void Los_seis_idiomas_tienen_las_mismas_claves_y_variables()
    {
        var english = Catalog("en");
        foreach (var language in SetupCommandLine.Languages)
        {
            var catalog = Catalog(language);
            Assert.Equal(english.Keys.Order(), catalog.Keys.Order());
            foreach (var (key, text) in english)
            {
                Assert.False(string.IsNullOrWhiteSpace(catalog[key]), $"{language}.{key} vacío");
                Assert.Equal(Variables(text), Variables(catalog[key]));
            }
        }
    }

    [Fact]
    public void Todas_las_claves_usadas_existen()
    {
        var english = Catalog("en");
        var xaml = File.ReadAllText(Path.Combine(SetupDir, "MainWindow.axaml"));
        var code = File.ReadAllText(Path.Combine(SetupDir, "SetupViewModel.cs"));
        var used = XamlKey().Matches(xaml).Select(m => m.Groups[1].Value)
            .Concat(CodeKey().Matches(code).Select(m => m.Groups[1].Value))
            .Concat(Enum.GetNames<SetupExitCode>().Where(n => n != nameof(SetupExitCode.Success)).Select(n => "error" + n))
            .Concat(Enum.GetNames<SetupStage>().Select(n => "stage" + n))
            .Concat(new[] { "InvalidArguments", "AccessDenied", "InsufficientSpace", "AlreadyInstalled" }.Select(n => "optionsError" + n));
        foreach (var key in used.Distinct())
            Assert.True(english.ContainsKey(key), $"Falta la clave '{key}' en los catálogos del instalador.");
    }

    private static string[] Variables(string text) =>
        Placeholder().Matches(text).Select(m => m.Value).Order().ToArray();

    [GeneratedRegex(@"\{\{\w+\}\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"T\[(\w+)\]")]
    private static partial Regex XamlKey();

    // Las claves compuestas ("error" + código) se cubren arriba con los enums.
    [GeneratedRegex(@"T(?:\.Format\(|\[)""(\w+)""(?!\s*\+)")]
    private static partial Regex CodeKey();
}
