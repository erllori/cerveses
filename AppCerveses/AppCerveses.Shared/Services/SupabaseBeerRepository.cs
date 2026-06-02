using AppCerveses.Shared.Models;
using Supabase.Postgrest;
using static Supabase.Postgrest.Constants;

namespace AppCerveses.Shared.Services;

public class SupabaseBeerRepository : IBeerRepository
{
    private readonly Supabase.Client _client;

    public SupabaseBeerRepository(Supabase.Client client) => _client = client;

    public async Task<List<Beer>> GetAllAsync()
    {
        var response = await _client.From<Beer>()
            .Order("name", Ordering.Ascending, NullPosition.Last)
            .Get();
        return response.Models;
    }

    public async Task<Beer?> GetByIdAsync(long id)
    {
        return await _client.From<Beer>()
            .Filter("id", Operator.Equals, id)
            .Single();
    }

    public async Task<Beer?> GetByBarcodeAsync(string barcode)
    {
        return await _client.From<Beer>()
            .Filter("barcode", Operator.Equals, barcode)
            .Single();
    }

    public async Task<Beer> AddAsync(Beer beer)
    {
        beer.UserId = ParseUserId();
        var response = await _client.From<Beer>().Insert(beer);
        return response.Models.First();
    }

    public async Task<Beer> UpdateAsync(Beer beer)
    {
        var response = await _client.From<Beer>().Update(beer);
        return response.Models.First();
    }

    public async Task DeleteAsync(long id)
    {
        await _client.From<Beer>().Filter("id", Operator.Equals, id).Delete();
    }

    private Guid? ParseUserId() =>
        Guid.TryParse(_client.Auth.CurrentUser?.Id, out var id) ? id : null;
}
