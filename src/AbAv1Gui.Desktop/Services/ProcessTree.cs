using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Suspender y reanudar un proceso con todos sus hijos (ab-av1 lanza ffmpeg).</summary>
public static partial class ProcessTree
{
    public static IReadOnlyList<int> Descendants(int pid)
    {
        var parents = OperatingSystem.IsWindows() ? WindowsParentMap() : null;
        var result = new List<int>();
        var pending = new Stack<int>([pid]);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            var children = parents is null
                ? UnixChildren(current)
                : parents.Where(kv => kv.Value == current).Select(kv => kv.Key);
            foreach (var child in children.Where(c => c != pid && !result.Contains(c)))
            {
                result.Add(child);
                pending.Push(child);
            }
        }
        return result;
    }

    public static void Suspend(int pid) => Signal(pid, suspend: true);
    public static void Resume(int pid) => Signal(pid, suspend: false);

    private static void Signal(int pid, bool suspend)
    {
        foreach (var id in Descendants(pid).Prepend(pid))
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    using var p = Process.GetProcessById(id);
                    _ = suspend ? NtSuspendProcess(p.Handle) : NtResumeProcess(p.Handle);
                }
                else
                {
                    var sig = OperatingSystem.IsMacOS() ? (suspend ? 17 : 19) : (suspend ? 19 : 18); // SIGSTOP / SIGCONT
                    _ = kill(id, sig);
                }
            }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // El proceso terminó entre la enumeración y la señal.
            }
        }
    }

    // shortcut: pgrep debe existir (procps); si falta, solo se suspende el proceso raíz.
    private static IEnumerable<int> UnixChildren(int pid)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("pgrep", ["-P", pid.ToString()])
            {
                RedirectStandardOutput = true, UseShellExecute = false,
            })!;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
        }
        catch (Exception)
        {
            return [];
        }
    }

    private static Dictionary<int, int> WindowsParentMap()
    {
        var map = new Dictionary<int, int>();
        var snapshot = CreateToolhelp32Snapshot(0x2, 0); // TH32CS_SNAPPROCESS
        if (snapshot == -1) return map;
        try
        {
            var entry = new ProcessEntry32 { dwSize = (uint)Marshal.SizeOf<ProcessEntry32>() };
            for (var ok = Process32FirstW(snapshot, ref entry); ok; ok = Process32NextW(snapshot, ref entry))
                map[(int)entry.th32ProcessID] = (int)entry.th32ParentProcessID;
        }
        finally
        {
            CloseHandle(snapshot);
        }
        return map;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry32
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
    }

    [DllImport("kernel32", SetLastError = true)] private static extern nint CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] private static extern bool Process32FirstW(nint snapshot, ref ProcessEntry32 entry);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] private static extern bool Process32NextW(nint snapshot, ref ProcessEntry32 entry);
    [DllImport("kernel32")] private static extern bool CloseHandle(nint handle);
    [LibraryImport("ntdll")] private static partial int NtSuspendProcess(nint handle);
    [LibraryImport("ntdll")] private static partial int NtResumeProcess(nint handle);
    [LibraryImport("libc", SetLastError = true)] private static partial int kill(int pid, int sig);
}
