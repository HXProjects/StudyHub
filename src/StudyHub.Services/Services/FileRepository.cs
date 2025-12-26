using System.Text.Json;

public class FileRepository
{
    public void SaveEntries<T>(List<T> entries, string filePath)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        string jsonString = JsonSerializer.Serialize(entries, options);
        File.WriteAllText(filePath, jsonString);
    }
    public List<T> LoadEntries<T>(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new List<T>();
        }

        string jsonString = File.ReadAllText(filePath);
        return JsonSerializer.Deserialize<List<T>>(jsonString) ?? new List<T>();
    }
}
