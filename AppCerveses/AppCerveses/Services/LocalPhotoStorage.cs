using AppCerveses.Shared.Services;

namespace AppCerveses.Services;

/// <summary>Desa fotos pròpies reduïdes a AppData/photos i retorna el nom de fitxer.</summary>
public class LocalPhotoStorage : IPhotoStorage
{
    public static string PhotosDir => Path.Combine(FileSystem.AppDataDirectory, "photos");

    public async Task<string?> UploadAsync(byte[] data, string fileExtension, string contentType)
    {
        try
        {
            Directory.CreateDirectory(PhotosDir);
            var jpeg = ImageResizer.ToJpeg(data);
            var name = $"{Guid.NewGuid():N}.jpg";
            await File.WriteAllBytesAsync(Path.Combine(PhotosDir, name), jpeg);
            return name;
        }
        catch
        {
            return null;
        }
    }
}
