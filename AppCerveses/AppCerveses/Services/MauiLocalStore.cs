using AppCerveses.Shared.Services;

namespace AppCerveses.Services;

/// <summary>Emmagatzematge local en fitxers dins del directori de dades de l'app.</summary>
public class MauiLocalStore : ILocalStore
{
    private static string PathFor(string key) =>
        Path.Combine(FileSystem.AppDataDirectory, $"{key}.json");

    public async Task<string?> GetAsync(string key)
    {
        var path = PathFor(key);
        return File.Exists(path) ? await File.ReadAllTextAsync(path) : null;
    }

    public Task SetAsync(string key, string value) =>
        File.WriteAllTextAsync(PathFor(key), value);
}
