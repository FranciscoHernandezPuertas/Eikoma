namespace AbAv1Gui.Setup.Engine;

/// <summary>Códigos de salida públicos (listados en /HELP, SetupCommandLine.Usage). No renumerar.</summary>
public enum SetupExitCode
{
    Success = 0,
    Error = 1,
    InvalidArguments = 2,
    Cancelled = 3,
    CorruptPackage = 4,
    InsufficientSpace = 5,
    AccessDenied = 6,
    FilesInUse = 7,
    AlreadyInstalled = 8,
    UpdateFailed = 9,
    UninstallFailed = 10,
    NotInstalled = 11,
    UnsupportedSystem = 12,
}

/// <summary>Error esperado del instalador: lleva el código de salida y si se restauró el estado previo.</summary>
public sealed class SetupException(SetupExitCode code, string message, Exception? inner = null, bool rolledBack = false)
    : Exception(message, inner)
{
    public SetupExitCode Code { get; } = code;
    public bool RolledBack { get; } = rolledBack;

    /// <summary>Traduce excepciones de E/S al código público más útil para scripts.</summary>
    public static SetupExitCode Classify(Exception ex) => ex switch
    {
        SetupException setup => setup.Code,
        OperationCanceledException => SetupExitCode.Cancelled,
        UnauthorizedAccessException => SetupExitCode.AccessDenied,
        // 0x20 ERROR_SHARING_VIOLATION, 0x21 ERROR_LOCK_VIOLATION
        IOException io when (io.HResult & 0xFFFF) is 0x20 or 0x21 => SetupExitCode.FilesInUse,
        // 0x70 ERROR_DISK_FULL, 0x27 ERROR_HANDLE_DISK_FULL
        IOException io when (io.HResult & 0xFFFF) is 0x70 or 0x27 => SetupExitCode.InsufficientSpace,
        _ => SetupExitCode.Error,
    };
}
