using System.Text.Json;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>
/// Col·lecció local persistida com un únic JSON via ILocalStore. La primera vegada
/// que s'hi accedeix, sembra la col·lecció des de l'<see cref="ISeedSource"/> (una sola
/// vegada, marcada de forma persistent).
/// </summary>
public class LocalBeerRepository : IBeerRepository
{
    internal const string Key = "collection";
    private const string SeededKey = "seeded";

    private readonly ILocalStore _store;
    private readonly ISeedSource _seed;
    private bool _seedChecked;

    public LocalBeerRepository(ILocalStore store, ISeedSource seed)
    {
        _store = store;
        _seed = seed;
    }

    /// <summary>Sembra la col·lecció el primer cop, si encara no s'ha fet mai.</summary>
    private async Task EnsureSeededAsync()
    {
        if (_seedChecked) return;
        _seedChecked = true;

        if (await _store.GetAsync(SeededKey) == "1") return;

        var seedJson = await _seed.ReadCollectionJsonAsync();
        if (!string.IsNullOrWhiteSpace(seedJson))
            await _store.SetAsync(Key, seedJson);
        await _store.SetAsync(SeededKey, "1");
    }

    private async Task<List<Beer>> LoadAsync()
    {
        await EnsureSeededAsync();
        var json = await _store.GetAsync(Key);
        if (string.IsNullOrEmpty(json)) return new();
        return JsonSerializer.Deserialize<List<Beer>>(json) ?? new();
    }

    private Task SaveAsync(List<Beer> beers) =>
        _store.SetAsync(Key, JsonSerializer.Serialize(beers));

    public Task<List<Beer>> GetAllAsync() => LoadAsync();

    public async Task<Beer?> GetByIdAsync(long id) =>
        (await LoadAsync()).FirstOrDefault(b => b.Id == id);

    public async Task<Beer?> GetByBarcodeAsync(string barcode) =>
        (await LoadAsync()).FirstOrDefault(b => b.Barcode == barcode);

    public async Task<Beer> AddAsync(Beer beer)
    {
        var beers = await LoadAsync();
        beer.Id = beers.Count == 0 ? 1 : beers.Max(b => b.Id) + 1;
        if (beer.CreatedAt == default) beer.CreatedAt = DateTime.Now;
        beers.Add(beer);
        await SaveAsync(beers);
        return beer;
    }

    public async Task<Beer> UpdateAsync(Beer beer)
    {
        var beers = await LoadAsync();
        var i = beers.FindIndex(b => b.Id == beer.Id);
        if (i >= 0) beers[i] = beer; else beers.Add(beer);
        await SaveAsync(beers);
        return beer;
    }

    public async Task DeleteAsync(long id)
    {
        var beers = await LoadAsync();
        beers.RemoveAll(b => b.Id == id);
        await SaveAsync(beers);
    }
}
