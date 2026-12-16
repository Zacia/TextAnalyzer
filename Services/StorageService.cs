using System.Text.Json;
using TextAnalyzer.Models;

namespace TextAnalyzer.Services;

public interface IStorage
{
    AppData Load();
    void Save(AppData data);
}

public class StorageService : IStorage
{
    private readonly string path;

    public StorageService(string path)
    {
        this.path = Path.GetFullPath(path);
    }

    public AppData Load()
    {
        try
        {
            string json = File.ReadAllText(path);
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("Documents", out _)
                || !root.TryGetProperty("StopWords", out _) || !root.TryGetProperty("FilterEnabled", out _)
                || !root.TryGetProperty("TopCount", out _))
                throw new JsonException();

            var data = JsonSerializer.Deserialize<AppData>(json);
            if (data?.Documents == null || data.StopWords == null || data.TopCount < 1 ||
                data.Documents.Any(d => d == null || string.IsNullOrWhiteSpace(d.Name)
                    || string.IsNullOrWhiteSpace(d.Content)) || data.StopWords.Any(string.IsNullOrWhiteSpace))
                throw new JsonException();
            return data;
        }
        catch (FileNotFoundException) { return new AppData(); }
        catch (DirectoryNotFoundException) { return new AppData(); }
        catch (JsonException)
        {
            // До начала новой сессии сохраняем исходный файл целиком.
            string backup = path + "." + Guid.NewGuid() + ".bak";
            File.Move(path, backup);
            throw new InvalidDataException($"Файл данных повреждён. Оригинал сохранён в {backup}");
        }
    }

    public void Save(AppData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Старый файл заменяем только после завершения записи.
        string temp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(data));
            File.Move(temp, path, true);
        }
        finally
        {
            File.Delete(temp);
        }
    }
}
