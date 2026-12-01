using System.Diagnostics;
using AbAv1Gui.Desktop.Services;

namespace AbAv1Gui.Tests;

public class UpdateInstallerTests
{
    private static void Sh(string script, string? cwd = null)
    {
        var start = new ProcessStartInfo("/bin/sh") { UseShellExecute = false, WorkingDirectory = cwd ?? "" };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(script);
        using var p = Process.Start(start)!;
        Assert.True(p.WaitForExit(30_000));
        Assert.Equal(0, p.ExitCode);
    }

    /// <summary>Script real con tar: cambia la carpeta, borra la vieja y abre la nueva con --resume. Rutas con espacio y apóstrofo.</summary>
    [SkippableFact]
    public void PortableScript_SwapsFolderAndRelaunches()
    {
        Skip.If(OperatingSystem.IsWindows(), "Script de sh para Linux y macOS");
        using var temp = new TempDir();
        var dir = Path.Combine(temp.Path, "Eikoma's app");
        var staging = Path.Combine(temp.Path, "staging", "Eikoma"); // carpeta raíz del .tar.gz de la release
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(staging);
        File.WriteAllText(Path.Combine(dir, "version"), "old");
        File.WriteAllText(Path.Combine(staging, "version"), "new");
        var marker = Path.Combine(temp.Path, "relaunched");
        File.WriteAllText(Path.Combine(staging, "Eikoma"), $"#!/bin/sh\necho \"$1\" > '{marker}'\n");
        var archive = Path.Combine(temp.Path, "update.tar.gz");
        Sh($"chmod +x Eikoma/Eikoma && tar -czf '{archive}' Eikoma", Path.GetDirectoryName(staging));

        // PID que ya no existe: el script no espera.
        Sh(UpdateInstaller.PortableScript(int.MaxValue, archive, dir, "Eikoma", resume: true));

        Assert.Equal("new", File.ReadAllText(Path.Combine(dir, "version")));
        Assert.False(Directory.Exists(dir + ".old"));
        Assert.False(File.Exists(archive));
        Assert.Equal("--resume", File.ReadAllText(marker).Trim());
    }

    [SkippableFact]
    public void PortableScript_BadArchive_KeepsOldFolder()
    {
        Skip.If(OperatingSystem.IsWindows(), "Script de sh para Linux y macOS");
        using var temp = new TempDir();
        var dir = Path.Combine(temp.Path, "app");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "version"), "old");
        var archive = Path.Combine(temp.Path, "broken.tar.gz");
        File.WriteAllText(archive, "not a tarball");

        // El exec final falla (no hay ejecutable en la versión vieja de prueba): se mira solo la carpeta.
        var script = UpdateInstaller.PortableScript(int.MaxValue, archive, dir, "Eikoma", resume: false).Replace("exec ", "true ");
        Sh(script);
        Assert.Equal("old", File.ReadAllText(Path.Combine(dir, "version")));
    }
}
