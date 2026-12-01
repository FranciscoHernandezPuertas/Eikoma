using System.Diagnostics;
using System.Runtime.Versioning;
using AbAv1Gui.Setup.Engine.Packaging;

namespace AbAv1Gui.Setup.Engine.Windows;

/// <summary>Procesos de AB-AV1 GUI que se ejecutan desde una carpeta de instalación concreta.</summary>
[SupportedOSPlatform("windows")]
public static class AppProcesses
{
    /// <summary>Solo los AbAv1Gui.exe de esta carpeta: nunca otra copia portable ni procesos ajenos.</summary>
    public static List<Process> FindIn(string directory)
    {
        var found = new List<Process>();
        foreach (var process in Process.GetProcessesByName(Product.ProcessName))
        {
            string? path = null;
            try { path = process.MainModule?.FileName; }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
            if (path is not null && SafePath.IsSameOrInside(path, directory)) found.Add(process);
            else process.Dispose();
        }
        return found;
    }

    public static bool AnyRunningIn(string directory)
    {
        var processes = FindIn(directory);
        foreach (var process in processes) process.Dispose();
        return processes.Count > 0;
    }

    /// <summary>
    /// Cierra la app: primero pide cerrar la ventana (la app guarda su estado) y,
    /// si sigue viva (p. ej. minimizada en la bandeja), la termina. La caché SQLite
    /// es transaccional, así que una terminación no la corrompe.
    /// </summary>
    public static void CloseIn(string directory, SetupLog log)
    {
        var processes = FindIn(directory);
        try
        {
            foreach (var process in processes)
            {
                log.Info($"Cerrando AB-AV1 GUI (PID {process.Id}).");
                try
                {
                    if (process.CloseMainWindow() && process.WaitForExit(TimeSpan.FromSeconds(8))) continue;
                    process.Kill(entireProcessTree: true);
                    if (!process.WaitForExit(TimeSpan.FromSeconds(10)))
                        throw new SetupException(SetupExitCode.FilesInUse, "AB-AV1 GUI sigue en ejecución y no se pudo cerrar.");
                }
                catch (InvalidOperationException)
                {
                    // Ya había terminado.
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    throw new SetupException(SetupExitCode.FilesInUse, $"No se pudo cerrar AB-AV1 GUI: {ex.Message}", ex);
                }
            }
        }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }
}
