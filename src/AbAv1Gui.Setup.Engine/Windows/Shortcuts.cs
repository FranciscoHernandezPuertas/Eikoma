using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace AbAv1Gui.Setup.Engine.Windows;

/// <summary>
/// Accesos directos .lnk con IShellLinkW/IPersistFile. COM generado en compilación
/// ([GeneratedComInterface]): funciona con trimming, a diferencia de [ComImport].
/// </summary>
[SupportedOSPlatform("windows")]
public static partial class Shortcuts
{
    private static readonly Guid ClsidShellLink = new("00021401-0000-0000-C000-000000000046");
    private const uint ClsctxInprocServer = 1;
    private const uint CoinitMultithreaded = 0;

    public static void Create(string shortcutPath, string target, string workingDirectory, string description)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(shortcutPath)!);
        var init = CoInitializeEx(0, CoinitMultithreaded);
        try
        {
            Marshal.ThrowExceptionForHR(CoCreateInstance(ClsidShellLink, 0, ClsctxInprocServer,
                typeof(IShellLinkW).GUID, out var pointer));
            object instance;
            try
            {
                instance = new StrategyBasedComWrappers().GetOrCreateObjectForComInstance(pointer, CreateObjectFlags.None);
            }
            finally
            {
                Marshal.Release(pointer);
            }
            var link = (IShellLinkW)instance;
            link.SetPath(target);
            link.SetWorkingDirectory(workingDirectory);
            link.SetDescription(description);
            link.SetIconLocation(target, 0);
            ((IPersistFile)instance).Save(shortcutPath, true);
        }
        finally
        {
            // S_OK o S_FALSE: este hilo inicializó COM y debe liberarlo; RPC_E_CHANGED_MODE no.
            if (init >= 0) CoUninitialize();
        }
    }

    [LibraryImport("ole32.dll")]
    private static partial int CoInitializeEx(nint reserved, uint coInit);

    [LibraryImport("ole32.dll")]
    private static partial void CoUninitialize();

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid clsid, nint outer, uint context, in Guid iid, out nint instance);

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    internal partial interface IShellLinkW
    {
        // El orden es el de la vtable de IShellLinkW: no reordenar.
        void GetPath(nint file, int maxPath, nint findData, uint flags);
        void GetIDList(out nint idList);
        void SetIDList(nint idList);
        void GetDescription(nint name, int maxName);
        void SetDescription(string name);
        void GetWorkingDirectory(nint directory, int maxPath);
        void SetWorkingDirectory(string directory);
        void GetArguments(nint arguments, int maxPath);
        void SetArguments(string arguments);
        void GetHotkey(out ushort hotkey);
        void SetHotkey(ushort hotkey);
        void GetShowCmd(out int showCommand);
        void SetShowCmd(int showCommand);
        void GetIconLocation(nint iconPath, int maxPath, out int iconIndex);
        void SetIconLocation(string iconPath, int iconIndex);
        void SetRelativePath(string relativePath, uint reserved);
        void Resolve(nint window, uint flags);
        void SetPath(string file);
    }

    [GeneratedComInterface(StringMarshalling = StringMarshalling.Utf16)]
    [Guid("0000010b-0000-0000-C000-000000000046")]
    internal partial interface IPersistFile
    {
        // IPersist::GetClassID va primero en la vtable.
        void GetClassID(out Guid classId);
        [PreserveSig] int IsDirty();
        void Load(string fileName, uint mode);
        void Save(string fileName, [MarshalAs(UnmanagedType.Bool)] bool remember);
        void SaveCompleted(string fileName);
        void GetCurFile(out nint fileName);
    }
}
