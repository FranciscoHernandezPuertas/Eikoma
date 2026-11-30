namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Una sola instancia por usuario: dos apps sobre la misma cola se pisarían queue.json y borrarían
/// el parcial de la otra al arrancar. El bloqueo es un archivo abierto en exclusiva (flock en Unix).
/// </summary>
public static class SingleInstance
{
    public static IDisposable? TryAcquire(string dataDir)
    {
        try
        {
            return new FileStream(Path.Combine(dataDir, "instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }
    }
}
