using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Windows: los procesos de ab-av1/ffmpeg van a un Job con KILL_ON_JOB_CLOSE. Si la app se cierra
/// o se cuelga, el SO los mata; sin esto quedaría un encoder huérfano escribiendo el parcial que la
/// siguiente sesión intenta borrar y recodificar.
/// </summary>
internal static partial class KillOnCloseJob
{
    private static readonly Lazy<nint> Job = new(Create);

    public static void Assign(Process process)
    {
        try
        {
            if (Job.Value != 0) AssignProcessToJobObject(Job.Value, process.Handle);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Proceso ya terminado: nada que vigilar.
        }
    }

    private static nint Create()
    {
        var job = CreateJobObjectW(0, null);
        if (job == 0) return 0;
        var info = new ExtendedLimitInformation { BasicLimitInformation = { LimitFlags = 0x2000 } }; // KILL_ON_JOB_CLOSE
        var size = Marshal.SizeOf<ExtendedLimitInformation>();
        var ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(info, ptr, false);
            if (!SetInformationJobObject(job, 9, ptr, (uint)size)) return 0; // JobObjectExtendedLimitInformation
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
        return job; // se mantiene abierto toda la vida del proceso: al cerrarse, el Job mata a sus hijos
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimitInformation
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperationCount, WriteOperationCount, OtherOperationCount, ReadTransferCount, WriteTransferCount, OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimitInformation
    {
        public BasicLimitInformation BasicLimitInformation;
        public IoCounters IoInfo;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateJobObjectW(nint attributes, string? name);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(nint job, int infoClass, nint info, uint length);

    [LibraryImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(nint job, nint process);
}
