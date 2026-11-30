using AbAv1Gui.Core.Tools;

namespace AbAv1Gui.Core.Runner;

public static class TempCleaner
{
    /// <summary>Borra los temporales que existan; los que no se pueden borrar (en uso) se devuelven y se dejan.</summary>
    public static IReadOnlyList<string> TryDeleteAll(IFileOps files, IEnumerable<string> paths)
    {
        var failed = new List<string>();
        foreach (var path in paths)
        {
            try
            {
                if (files.Exists(path)) files.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                failed.Add(path);
            }
        }
        return failed;
    }
}
