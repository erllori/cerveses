using System.Text.Json;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Col·lecció local persistida com un únic JSON via ILocalStore.</summary>
public class LocalBeerRepository : IBeerRepository
{
    internal const string Key = "collection";
    private readonly ILocalStore _store;

    public LocalBeerRepository(ILocalStore store) => _store = store;

    private async Task<List<Beer>> LoadAsync()
    {
        var json = await _store.GetAsync(Key);
        if (string.IsNullOrEmpty(json)) return new();
        return JsonSerializer.Deserialize<List<Beer>>(json) ?? new();
    }

    private Task SaveAsync(List<Beer> beers) =>
        _store.SetAsync(Key, JsonSerializer.Serialize(beers));

    public async Task<bool> IsEmptyAsync() => (await LoadAsync()).Count == 0;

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

    /// <summary>Reemplaça tota la col·lecció (usat per la sembra inicial).</summary>
    public Task ReplaceAllAsync(List<Beer> beers) => SaveAsync(beers);
}
