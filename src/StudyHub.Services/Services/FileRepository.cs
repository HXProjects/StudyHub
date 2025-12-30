using System.Text.Json;

public class FileRepository
{
    public async Task SaveEntries<T>(List<T> entries, string filePath)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        string jsonString = JsonSerializer.Serialize(entries, options);
        
        // Use FileShare.Read to allow other processes to read while we write
        using (var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.Read))
        using (var writer = new StreamWriter(fileStream))
        {
            await writer.WriteAsync(jsonString);
        }
    }

    public async Task<List<T>> LoadEntries<T>(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new List<T>();
        }

        // Use FileShare.ReadWrite to allow concurrent access
        using (var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var reader = new StreamReader(fileStream))
        {
            string jsonString = await reader.ReadToEndAsync();
            return JsonSerializer.Deserialize<List<T>>(jsonString) ?? new List<T>();
        }
    }
}
