using AppCerveses.Shared.Config;

namespace AppCerveses.Shared.Services;

public class SupabasePhotoStorage : IPhotoStorage
{
    private readonly Supabase.Client _client;

    public SupabasePhotoStorage(Supabase.Client client) => _client = client;

    public async Task<string?> UploadAsync(byte[] data, string fileExtension, string contentType)
    {
        var userId = _client.Auth.CurrentUser?.Id ?? "anon";
        var path = $"{userId}/{Guid.NewGuid():N}{fileExtension}";

        var bucket = _client.Storage.From(AppConfig.BeerPhotosBucket);
        await bucket.Upload(data, path, new Supabase.Storage.FileOptions { ContentType = contentType, Upsert = false });
        return bucket.GetPublicUrl(path);
    }
}
