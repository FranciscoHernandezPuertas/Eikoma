using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Tiempo desde la última pulsación o movimiento del ratón.</summary>
public static partial class IdleTime
{
    private static bool _unsupported;

    /// <summary>En Linux hace falta xprintidle (X11); sin él la opción no se ofrece.</summary>
    public static bool IsSupported => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() || Get() is not null;

    public static TimeSpan? Get()
    {
        if (_unsupported) return null;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
                return GetLastInputInfo(ref info) ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Time)) : null;
            }
            if (OperatingSystem.IsMacOS())
            {
                var match = HidIdle().Match(Output("ioreg", "-c", "IOHIDSystem", "-d", "4"));
                return match.Success ? TimeSpan.FromTicks(long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) / 100) : null;
            }
            // Un fallo puntual (sin DISPLAY justo al iniciar sesión) no desactiva la función: solo si no existe.
            return long.TryParse(Output("xprintidle").Trim(), CultureInfo.InvariantCulture, out var ms) ? TimeSpan.FromMilliseconds(ms) : null;
        }
        catch (Win32Exception)
        {
            return Unsupported(); // la herramienta no existe
        }
    }

    private static TimeSpan? Unsupported()
    {
        _unsupported = true;
        return null;
    }

    private static string Output(string exe, params string[] args)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, args) { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true })!;
        // Corre en el hilo de UI: un ioreg o xprintidle colgado no puede congelar la ventana.
        var read = p.StandardOutput.ReadToEndAsync();
        if (read.Wait(2000)) return read.Result;
        try { p.Kill(); } catch (InvalidOperationException) { }
        return "";
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [LibraryImport("user32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLastInputInfo(ref LastInputInfo info);

    [GeneratedRegex(@"""HIDIdleTime""\s*=\s*(\d+)")]
    private static partial Regex HidIdle();
}

/// <summary>Impide que el equipo se suspenda mientras convierte (sí puede apagarse la pantalla).</summary>
public static partial class KeepAwake
{
    private static Process? _inhibitor;
    private static bool _on;

    /// <summary>En Windows el estado va con el hilo que llama: siempre desde el hilo de UI.</summary>
    public static void Set(bool on)
    {
        if (on == _on) return;
        _on = on;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                SetThreadExecutionState(on ? EsContinuous | EsSystemRequired : EsContinuous);
                return;
            }
            if (!on)
            {
                try { _inhibitor?.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
                _inhibitor?.Dispose();
                _inhibitor = null;
                return;
            }
            // Los dos terminan solos si Eikoma se cierra de golpe.
            var pid = Environment.ProcessId.ToString(CultureInfo.InvariantCulture);
            _inhibitor = OperatingSystem.IsMacOS()
                ? Process.Start(new ProcessStartInfo("caffeinate", ["-i", "-w", pid]) { UseShellExecute = false, CreateNoWindow = true })
                : Process.Start(new ProcessStartInfo("systemd-inhibit",
                    ["--what=sleep:idle", "--who=Eikoma", "--why=Converting video", "--mode=block", "sh", "-c", $"while kill -0 {pid} 2>/dev/null; do sleep 30; done"])
                    { UseShellExecute = false, CreateNoWindow = true });
        }
        catch (Win32Exception)
        {
            // Sin caffeinate/systemd-inhibit: se convierte igual, pero el SO puede suspender.
        }
    }

    private const uint EsContinuous = 0x80000000;
    private const uint EsSystemRequired = 0x00000001;

    [LibraryImport("kernel32")]
    private static partial uint SetThreadExecutionState(uint flags);
}

/// <summary>
/// Despierta el PC (suspendido, con la app abierta) a una hora dada. Solo Windows: en Linux y macOS hace falta
/// ser administrador (rtcwake, pmset). Requiere "Permitir temporizadores de reactivación" en el plan de energía.
/// </summary>
public static partial class WakeTimer
{
    private static SafeWaitHandle? _timer;

    public static bool IsSupported => OperatingSystem.IsWindows();

    public static void Arm(DateTime local)
    {
        if (!OperatingSystem.IsWindows()) return;
        _timer ??= CreateWaitableTimerW(IntPtr.Zero, true, null);
        if (_timer.IsInvalid) return;
        var due = local.ToFileTimeUtc(); // positivo = hora absoluta
        SetWaitableTimer(_timer, ref due, 0, IntPtr.Zero, IntPtr.Zero, true);
    }

    public static void Disarm()
    {
        if (_timer is { IsInvalid: false } t) CancelWaitableTimer(t);
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeWaitHandle CreateWaitableTimerW(IntPtr attributes, [MarshalAs(UnmanagedType.Bool)] bool manualReset, string? name);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWaitableTimer(SafeWaitHandle timer, ref long dueTime, int period, IntPtr completion, IntPtr arg,
        [MarshalAs(UnmanagedType.Bool)] bool resume);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CancelWaitableTimer(SafeWaitHandle timer);
}

/// <summary>Abrir Eikoma al iniciar sesión, en la bandeja y reanudando la cola.</summary>
public static class Autostart
{
    private const string Name = "Eikoma";
    public const string Args = "--tray --resume";

    /// <summary>El AppImage se mueve de sitio al actualizarse por fuera: se apunta al archivo, no al punto de montaje.</summary>
    private static string Exe => Environment.GetEnvironmentVariable("APPIMAGE") is { Length: > 0 } appImage ? appImage : Environment.ProcessPath!;

    public static void Apply(bool enabled)
    {
        if (OperatingSystem.IsWindows()) ApplyWindows(enabled);
        else if (OperatingSystem.IsMacOS())
            Write(Path.Combine(Home, "Library", "LaunchAgents", "io.github.franciscohernandezpuertas.eikoma.plist"), enabled, $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                <plist version="1.0"><dict>
                  <key>Label</key><string>io.github.franciscohernandezpuertas.eikoma</string>
                  <key>ProgramArguments</key><array><string>{System.Security.SecurityElement.Escape(Exe)}</string><string>--tray</string><string>--resume</string></array>
                  <key>RunAtLoad</key><true/>
                </dict></plist>
                """);
        else
            Write(Path.Combine(Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } x ? x : Path.Combine(Home, ".config"),
                "autostart", "eikoma.desktop"), enabled, $"""
                [Desktop Entry]
                Type=Application
                Name=Eikoma
                Exec={DesktopExec(Exe)} {Args}
                X-GNOME-Autostart-enabled=true
                """);
    }

    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>Ruta entrecomillada para Exec= según la especificación de .desktop (comillas, luego escape de cadena y %).</summary>
    public static string DesktopExec(string path)
    {
        if (path.IndexOfAny(['\n', '\r']) >= 0) throw new IOException("Invalid path");
        var quoted = "\"" + path.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)
            .Replace("`", "\\`", StringComparison.Ordinal).Replace("$", "\\$", StringComparison.Ordinal) + "\"";
        return quoted.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "%%", StringComparison.Ordinal);
    }

    private static void Write(string path, bool enabled, string content)
    {
        if (!enabled) { File.Delete(path); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content + "\n", new UTF8Encoding(false));
    }

    [SupportedOSPlatform("windows")]
    private static void ApplyWindows(bool enabled)
    {
        using var run = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
        if (enabled) run.SetValue(Name, $"\"{Exe}\" {Args}");
        else run.DeleteValue(Name, throwOnMissingValue: false);
    }
}

/// <summary>Avisos al móvil con ntfy (app gratuita; el tema hace de dirección). Un fallo de red nunca afecta a la cola.</summary>
public static class Notifier
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    public static bool IsValidUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

    /// <returns>null si se envió; si no, el motivo.</returns>
    public static async Task<string?> SendAsync(string? url, string title, string message, string tag)
    {
        if (!IsValidUrl(url)) return "invalid url";
        try
        {
            // El título va en la query: las cabeceras HTTP no admiten tildes.
            var target = $"{url}{(url!.Contains('?', StringComparison.Ordinal) ? '&' : '?')}title={Uri.EscapeDataString(title)}&tags={tag}";
            using var response = await Http.PostAsync(target, new StringContent(message, Encoding.UTF8, "text/plain"));
            return response.IsSuccessStatusCode ? null : $"HTTP {(int)response.StatusCode}";
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return e.Message;
        }
    }
}
