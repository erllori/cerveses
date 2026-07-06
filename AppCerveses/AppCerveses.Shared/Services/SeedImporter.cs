using System.Text.Json;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Carrega la col·lecció sembrada si el magatzem local és buit.</summary>
public class SeedImporter
{
    private readonly LocalBeerRepository _repo;
    private readonly ISeedSource _source;

    public SeedImporter(LocalBeerRepository repo, ISeedSource source)
    {
        _repo = repo;
        _source = source;
    }

    public async Task EnsureSeededAsync()
    {
        if (!await _repo.IsEmptyAsync()) return;

        var json = await _source.ReadCollectionJsonAsync();
        if (string.IsNullOrEmpty(json)) return;

        var beers = JsonSerializer.Deserialize<List<Beer>>(json) ?? new();
        if (beers.Count > 0) await _repo.ReplaceAllAsync(beers);
    }
}
