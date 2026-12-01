namespace AbAv1Gui.Tests;

/// <summary>Raíz del repo (donde está AbAv1Gui.slnx), para leer archivos versionados desde los tests.</summary>
internal static class RepoPaths
{
    public static string Root { get; } = FindRoot();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "AbAv1Gui.slnx"))) return dir.FullName;
        throw new DirectoryNotFoundException("No se encontró la raíz del repo (AbAv1Gui.slnx).");
    }
}

/// <summary>Directorio temporal aislado por test (copia de TempDir de los tests de Vine Orb).</summary>
internal sealed class TempDir : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "abav1-tests-" + Guid.NewGuid().ToString("N"));

    public TempDir() => Directory.CreateDirectory(Path);

    public void Dispose()
    {
        try { Directory.Delete(Path, true); } catch (Exception) { /* mejor esfuerzo */ }
    }
}
