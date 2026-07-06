using AppCerveses.Shared.Services;

namespace AppCerveses.Services;

/// <summary>Llegeix la col·lecció de sembra empaquetada com a MauiAsset (seed/collection.json).</summary>
public class MauiSeedSource : ISeedSource
{
    public async Task<string?> ReadCollectionJsonAsync()
    {
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("seed/collection.json");
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }
}
