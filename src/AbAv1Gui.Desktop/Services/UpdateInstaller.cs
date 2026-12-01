using System.ComponentModel;
using System.Diagnostics;
using AbAv1Gui.Core.Updates;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Aplica una actualización ya descargada y verificada: la app se cierra y la versión nueva se abre sola. En Linux
/// y macOS un script de sh espera a que este proceso termine (la instancia única no dejaría abrir la nueva antes).
/// </summary>
public static class UpdateInstaller
{
    /// <param name="resume">Abrir la versión nueva con --resume (la cola estaba en marcha cuando se pidió).</param>
    /// <returns>false si no se puede aplicar aquí (sin permiso de escritura, o el sistema no deja lanzar el
    /// instalador): la app sigue abierta y hay que abrir la página de la release.</returns>
    public static bool Install(string file, InstallKind kind, bool resume, Action shutdown)
    {
        try
        {
            switch (kind)
            {
                case InstallKind.WindowsSetup:
                    var setup = new ProcessStartInfo(file) { UseShellExecute = false };
                    foreach (var arg in new[] { "/SILENT", "/UPDATE", resume ? "/RELAUNCH=resume" : "/RELAUNCH" }) setup.ArgumentList.Add(arg);
                    Process.Start(setup)?.Dispose();
                    break;
                case InstallKind.AppImage:
                    var target = Environment.GetEnvironmentVariable("APPIMAGE");
                    if (string.IsNullOrEmpty(target) || !CanWrite(Path.GetDirectoryName(target)!)) return false;
                    RunAfterExit(AppImageScript(Environment.ProcessId, file, target, resume));
                    break;
                case InstallKind.Portable:
                    var dir = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
                    if (!CanWrite(Path.GetDirectoryName(dir)!)) return false;
                    RunAfterExit(PortableScript(Environment.ProcessId, file, dir, Path.GetFileNameWithoutExtension(Environment.ProcessPath!), resume));
                    break;
                default:
                    return false;
            }
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return false; // p. ej. el antivirus bloquea el Setup.exe descargado
        }
        shutdown();
        return true;
    }

    public static string AppImageScript(int pid, string file, string target, bool resume) =>
        $"{WaitFor(pid)} mv -f {Q(file)} {Q(target)} && chmod +x {Q(target)}; exec {Q(target)}{Args(resume)}";

    /// <summary>
    /// El .tar.gz trae una carpeta raíz (AB-AV1-GUI/): se descomprime sin ella al lado, se cambian las carpetas
    /// y, si el cambio falla, la anterior vuelve a su sitio. La copia vieja solo se borra si la nueva quedó puesta.
    /// </summary>
    public static string PortableScript(int pid, string archive, string dir, string exeName, bool resume)
    {
        string fresh = Q(dir + ".new"), old = Q(dir + ".old"), current = Q(dir);
        return $"{WaitFor(pid)} rm -rf {fresh} {old} && mkdir -p {fresh} && tar -xzf {Q(archive)} -C {fresh} --strip-components=1" +
               $" && [ -x {Q(Path.Combine(dir + ".new", exeName))} ] && mv {current} {old} && {{ mv {fresh} {current} || mv {old} {current}; }};" +
               $" [ -d {current} ] && rm -rf {old}; rm -rf {fresh} {Q(archive)}; exec {Q(Path.Combine(dir, exeName))}{Args(resume)}";
    }

    private static string Args(bool resume) => resume ? " --resume" : "";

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
