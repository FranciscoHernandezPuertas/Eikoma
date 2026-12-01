using System.Diagnostics;
using AbAv1Gui.Core.Updates;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Aplica una actualización ya descargada y verificada. La app se cierra y la versión nueva se abre con
/// --resume (sin pendientes no hace nada). En Linux y macOS un script de sh espera a que este proceso termine:
/// la instancia única no dejaría abrir la nueva antes.
/// </summary>
public static class UpdateInstaller
{
    /// <returns>false si no se puede aplicar aquí (sin permiso de escritura): entonces hay que abrir la página.</returns>
    public static bool Install(UpdateInfo info, string file, InstallKind kind, Action shutdown)
    {
        switch (kind)
        {
            case InstallKind.WindowsSetup:
                var setup = new ProcessStartInfo(file) { UseShellExecute = false };
                foreach (var arg in new[] { "/SILENT", "/UPDATE", "/RELAUNCH" }) setup.ArgumentList.Add(arg);
                Process.Start(setup)?.Dispose();
                break;
            case InstallKind.AppImage:
                var target = Environment.GetEnvironmentVariable("APPIMAGE");
                if (string.IsNullOrEmpty(target) || !CanWrite(Path.GetDirectoryName(target)!)) return false;
                RunAfterExit(AppImageScript(Environment.ProcessId, file, target));
                break;
            case InstallKind.Portable:
                var dir = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
                if (!CanWrite(Path.GetDirectoryName(dir)!)) return false;
                RunAfterExit(PortableScript(Environment.ProcessId, file, dir, Path.GetFileNameWithoutExtension(Environment.ProcessPath!)));
                break;
            default:
                return false;
        }
        shutdown();
        return true;
    }

    public static string AppImageScript(int pid, string file, string target) =>
        $"{WaitFor(pid)} mv -f {Q(file)} {Q(target)} && chmod +x {Q(target)}; exec {Q(target)} --resume";

    /// <summary>Descomprime al lado, cambia las carpetas y, si el cambio falla, deja la anterior en su sitio.</summary>
    public static string PortableScript(int pid, string archive, string dir, string exeName)
    {
        string fresh = Q(dir + ".new"), old = Q(dir + ".old"), current = Q(dir);
        return $"{WaitFor(pid)} rm -rf {fresh} {old} && mkdir -p {fresh} && tar -xzf {Q(archive)} -C {fresh}" +
               $" && mv {current} {old} && {{ mv {fresh} {current} || mv {old} {current}; }}; rm -rf {fresh} {old} {Q(archive)};" +
               $" exec {Q(Path.Combine(dir, exeName))} --resume";
    }

    private static string WaitFor(int pid) => $"while kill -0 {pid} 2>/dev/null; do sleep 0.5; done;";

    private static void RunAfterExit(string script)
    {
        var sh = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
        sh.ArgumentList.Add("-c");
        sh.ArgumentList.Add(script);
        Process.Start(sh)?.Dispose();
    }

    private static string Q(string value) => "'" + value.Replace("'", "'\\''") + "'";

    private static bool CanWrite(string dir)
    {
        try
        {
            var probe = Path.Combine(dir, $".abav1-write-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
