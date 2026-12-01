using AbAv1Gui.Setup.Engine;
using Xunit;

namespace AbAv1Gui.Tests.Setup;

public class SetupCommandLineTests
{
    [Fact]
    public void Relaunch_IsParsed()
    {
        var line = SetupCommandLine.Parse(["/SILENT", "/UPDATE", "/RELAUNCH"]);
        Assert.True(line.Relaunch);
        Assert.False(line.RelaunchResume);
        Assert.True(line.UpdateOnly);
        Assert.True(SetupCommandLine.Parse(["/RELAUNCH=resume"]).RelaunchResume);
        Assert.False(SetupCommandLine.Parse(["/SILENT"]).Relaunch);
        Assert.Throws<SetupException>(() => SetupCommandLine.Parse(["/RELAUNCH=otra"]));
    }

    [Fact]
    public void Languages_AreEsAndEn()
    {
        Assert.Equal(["en", "es"], SetupCommandLine.Languages);
        Assert.Throws<SetupException>(() => SetupCommandLine.Parse(["/LANG=fr"]));
    }

    [Fact]
    public void Acepta_la_linea_tipica_de_Inno_Setup()
    {
        var line = SetupCommandLine.Parse(["/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", @"/DIR=C:\Apps\VINE ORB", "/lang=ES", "/TASKS=desktopicon"]);
        Assert.True(line.VerySilent);
        Assert.True(line.SuppressMessageBoxes);
        Assert.Equal(@"C:\Apps\VINE ORB", line.Directory);
        Assert.Equal("es", line.Language);
        Assert.True(line.DesktopShortcut);
        Assert.Equal(SetupMode.Install, line.Mode);
    }

    [Fact]
    public void Sin_argumentos_es_instalacion_con_asistente()
    {
        var line = SetupCommandLine.Parse([]);
        Assert.False(line.Unattended);
        Assert.Null(line.DesktopShortcut);
    }

    [Theory]
    [InlineData("/UNINSTALL", SetupMode.Uninstall)]
    [InlineData("/VERIFY", SetupMode.Verify)]
    [InlineData("/?", SetupMode.Help)]
    [InlineData("-help", SetupMode.Help)]
    public void Modos(string arg, SetupMode mode) => Assert.Equal(mode, SetupCommandLine.Parse([arg]).Mode);

    [Theory]
    [InlineData("/TASKS=!desktopicon", false)]
    [InlineData("/TASKS=", false)]
    [InlineData("/MERGETASKS=desktopicon", true)]
    public void Tareas(string arg, bool desktop) => Assert.Equal(desktop, SetupCommandLine.Parse([arg]).DesktopShortcut);

    [Fact]
    public void Log_sin_valor_usa_temp()
    {
        Assert.StartsWith(Path.GetTempPath(), SetupCommandLine.Parse(["/LOG"]).LogPath);
        Assert.Equal(@"C:\l.txt", SetupCommandLine.Parse([@"/LOG=""C:\l.txt"""]).LogPath);
    }

    [Theory]
    [InlineData("/FOO")]
    [InlineData("VERYSILENT")]
    [InlineData("/DIR")]
    [InlineData("/DIR=")]
    [InlineData("/LANG=pt")]
    [InlineData("/TASKS=quicklaunch")]
    [InlineData("/")]
    public void Argumentos_invalidos_fallan_con_codigo_2(string arg)
    {
        var error = Assert.Throws<SetupException>(() => SetupCommandLine.Parse([arg]));
        Assert.Equal(SetupExitCode.InvalidArguments, error.Code);
        Assert.Equal(2, (int)error.Code);
    }
}
