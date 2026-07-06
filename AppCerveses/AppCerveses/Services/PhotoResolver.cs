using AppCerveses.Shared.Services;

namespace AppCerveses.Services;

/// <summary>Resol un nom de fitxer de foto a un data-URI (AppData primer, si no el paquet).</summary>
public class PhotoResolver : IPhotoResolver
{
    public async Task<string?> ToDataUriAsync(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference)) return null;
        if (reference.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return reference;

        // 1) Foto pròpia (nova/editada) a AppData
        var local = Path.Combine(LocalPhotoStorage.PhotosDir, reference);
        if (File.Exists(local))
            return ToDataUri(await File.ReadAllBytesAsync(local));

        // 2) Foto de sembra empaquetada a l'APK
        try
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync($"seed/photos/{reference}");
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return ToDataUri(ms.ToArray());
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private static string ToDataUri(byte[] bytes) =>
        $"data:image/jpeg;base64,{Convert.ToBase64String(bytes)}";
}
