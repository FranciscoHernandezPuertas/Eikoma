using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Desktop.Services;

public sealed partial class SystemFileOps : IFileOps
{
    public bool Exists(string path) => File.Exists(path);
    public long Size(string path) => new FileInfo(path).Length;
    /// <summary>Solo se usa con temporales propios (.partial.mkv, .clean.*).</summary>
    public void Delete(string path) => File.Delete(path);
    public void Move(string from, string to) => File.Move(from, to, overwrite: false);
    /// <summary>En Windows vale también para rutas UNC (\\NAS\share), donde DriveInfo lanza.</summary>
    public long FreeBytes(string directory)
    {
        var full = Path.GetFullPath(directory);
        if (OperatingSystem.IsWindows())
            return GetDiskFreeSpaceExW(full, out var available, out _, out _)
                ? (long)available
                : throw new IOException($"GetDiskFreeSpaceEx {Marshal.GetLastPInvokeError()} para {full}");
        return new DriveInfo(Path.GetPathRoot(full)!).AvailableFreeSpace;
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetDiskFreeSpaceExW(string directory, out ulong available, out ulong total, out ulong free);
    public void EnsureDirectory(string path) => Directory.CreateDirectory(path);

    public void DeleteDirectory(string path)
    {
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    }

    public string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ab-av1-gui");
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>Papelera del SO. Nunca borra de forma definitiva: si no hay papelera, lanza y el original se queda.</summary>
    public void Trash(string path)
    {
        var full = Path.GetFullPath(path);
        if (OperatingSystem.IsWindows()) TrashWindows(full);
        else if (OperatingSystem.IsMacOS())
            RunOrThrow("osascript", ["-e", "on run argv", "-e", "tell application \"Finder\" to delete (POSIX file (item 1 of argv) as alias)", "-e", "end run", full]);
        else TrashLinux(full);
        if (File.Exists(full)) throw new IOException($"no se pudo enviar a la papelera: {full}");
    }

    private static void TrashWindows(string full)
    {
        // Las unidades de red y extraíbles no tienen papelera: Windows borraría sin más.
        if (new DriveInfo(Path.GetPathRoot(full)!).DriveType != DriveType.Fixed)
            throw new IOException($"la unidad de {full} no tiene papelera");
        var op = new ShFileOpStruct
        {
            wFunc = 3, // FO_DELETE
            pFrom = full + "\0\0",
            // FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI | FOF_WANTNUKEWARNING:
            // si un archivo no cabe en la papelera, Windows pregunta en vez de borrarlo.
            fFlags = 0x40 | 0x10 | 0x4 | 0x400 | 0x4000,
        };
        var rc = SHFileOperationW(ref op);
        if (rc != 0 || op.fAnyOperationsAborted) throw new IOException($"SHFileOperation {rc} para {full}");
    }

    private static void TrashLinux(string full)
    {
        try
        {
            RunOrThrow("gio", ["trash", full]);
            return;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or IOException)
        {
            // Sin gio: papelera freedesktop del usuario.
        }
        var home = Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } x
            ? x : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        var files = Path.Combine(home, "Trash", "files");
        var info = Path.Combine(home, "Trash", "info");
        Directory.CreateDirectory(files);
        Directory.CreateDirectory(info);
        var name = Path.GetFileName(full);
        for (var n = 2; File.Exists(Path.Combine(files, name)); n++)
            name = $"{Path.GetFileNameWithoutExtension(full)}.{n}{Path.GetExtension(full)}";
        File.WriteAllText(Path.Combine(info, name + ".trashinfo"),
            $"[Trash Info]\nPath={Uri.EscapeDataString(full).Replace("%2F", "/")}\nDeletionDate={DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)}\n");
        File.Move(full, Path.Combine(files, name));
    }

    private static void RunOrThrow(string exe, IEnumerable<string> args)
    {
        using var p = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true })!;
        p.WaitForExit();
        if (p.ExitCode != 0) throw new IOException($"{exe} terminó con código {p.ExitCode}");
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShFileOpStruct
    {
        public nint hwnd;
        public uint wFunc;
        [MarshalAs(UnmanagedType.LPWStr)] public string pFrom;
        [MarshalAs(UnmanagedType.LPWStr)] public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)] public bool fAnyOperationsAborted;
        public nint hNameMappings;
        [MarshalAs(UnmanagedType.LPWStr)] public string? lpszProgressTitle;
    }

    [DllImport("shell32", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperationW(ref ShFileOpStruct op);
}
