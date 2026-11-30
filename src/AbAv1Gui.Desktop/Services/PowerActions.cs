using System.Diagnostics;
using System.Runtime.InteropServices;
using AbAv1Gui.Core.Settings;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Acción al terminar la cola. CloseApp lo resuelve la ventana.</summary>
public static partial class PowerActions
{
    public static bool IsSupported(PostQueueAction a) => a switch
    {
        PostQueueAction.Hibernate => !OperatingSystem.IsMacOS(),
        _ => true,
    };

    public static void Execute(PostQueueAction a)
    {
        if (a is PostQueueAction.None or PostQueueAction.CloseApp || !IsSupported(a)) return;
        if (OperatingSystem.IsWindows())
        {
            switch (a)
            {
                case PostQueueAction.Shutdown: Run("shutdown", "/s", "/t", "0"); break;
                case PostQueueAction.Sleep: SetSuspendState(false, false, false); break;
                case PostQueueAction.Hibernate: SetSuspendState(true, false, false); break;
            }
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (a == PostQueueAction.Shutdown) Run("osascript", "-e", "tell app \"System Events\" to shut down");
            else Run("pmset", "sleepnow");
        }
        else
        {
            Run("systemctl", a switch
            {
                PostQueueAction.Shutdown => "poweroff",
                PostQueueAction.Hibernate => "hibernate",
                _ => "suspend",
            });
        }
    }

    private static void Run(string exe, params string[] args) =>
        Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true })?.Dispose();

    [LibraryImport("powrprof")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetSuspendState([MarshalAs(UnmanagedType.Bool)] bool hibernate,
        [MarshalAs(UnmanagedType.Bool)] bool force, [MarshalAs(UnmanagedType.Bool)] bool disableWakeEvent);
}
