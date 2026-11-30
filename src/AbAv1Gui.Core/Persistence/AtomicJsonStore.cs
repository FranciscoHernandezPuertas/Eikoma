using System.Text.Json;
using System.Text.Json.Serialization;

namespace AbAv1Gui.Core.Persistence;

/// <summary>
/// JSON en disco que sobrevive a un corte de luz: se escribe a <c>.tmp</c>, se vuelca a disco
/// y se reemplaza el archivo; la versión anterior queda en <c>.bak</c> como respaldo.
/// </summary>
public sealed class AtomicJsonStore<T>(string path) where T : class
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly object _gate = new();

    public T Load(Func<T> fallback)
    {
        lock (_gate)
            return TryRead(path) ?? TryRead(path + ".bak") ?? fallback();
    }

    public void Save(T value)
    {
        lock (_gate)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            var tmp = path + ".tmp";
            using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(stream, value, Options);
                stream.Flush(flushToDisk: true);
            }
            // Solo se respalda un principal legible: un .bak corrupto no serviría de nada.
            if (TryRead(path) is not null) File.Copy(path, path + ".bak", overwrite: true);
            File.Move(tmp, path, overwrite: true);
        }
    }

    private static T? TryRead(string file)
    {
        try
        {
            return File.Exists(file) ? JsonSerializer.Deserialize<T>(File.ReadAllText(file), Options) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
