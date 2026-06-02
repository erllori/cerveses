using System.Text.Json;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>
/// Cau é local de la col·lecció perquè "tinc-la?" i el llistat responguin
/// a l'instant i fins i tot sense connexió (online-first).
/// </summary>
public class CollectionCache
{
    private const string Key = "beers_cache";
    private readonly ILocalStore _store;

    public CollectionCache(ILocalStore store) => _store = store;

    public async Task SaveAsync(IEnumerable<Beer> beers)
    {
        try
        {
            await _store.SetAsync(Key, JsonSerializer.Serialize(beers.ToList()));
        }
        catch
        {
            // El cau é és best-effort; si no es pot desar, no és crític.
        }
    }

    public async Task<List<Beer>> LoadAsync()
    {
        try
        {
            var json = await _store.GetAsync(Key);
            if (string.IsNullOrEmpty(json)) return new();
            return JsonSerializer.Deserialize<List<Beer>>(json) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public async Task<Beer?> FindByBarcodeAsync(string barcode)
    {
        var beers = await LoadAsync();
        return beers.FirstOrDefault(b => b.Barcode == barcode);
    }
}
