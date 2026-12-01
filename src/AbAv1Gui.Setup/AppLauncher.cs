using System.Diagnostics;
using AbAv1Gui.Setup.Engine;

namespace AbAv1Gui.Setup;

/// <summary>Abre la app instalada; un fallo solo se anota (la instalación ya terminó bien).</summary>
internal static class AppLauncher
{
    public static void Launch(string directory, string? arguments, SetupLog log)
    {
        var exe = Path.Combine(directory, Product.ExeName);
        try
        {
            Process.Start(new ProcessStartInfo(exe, arguments ?? "") { UseShellExecute = true, WorkingDirectory = directory })?.Dispose();
        }
        catch (Exception ex)
        {
            log.Warn($"No se pudo iniciar AB-AV1 GUI: {ex.Message}");
        }
    }
}
