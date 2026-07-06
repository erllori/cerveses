namespace AppCerveses.Shared.Services;

/// <summary>Desa fotos pròpies de cerveses a l'emmagatzematge local.</summary>
public interface IPhotoStorage
{
    /// <summary>
    /// Desa una imatge (reduïda) i retorna el nom de fitxer per referenciar-la, o <c>null</c> si falla.
    /// </summary>
    Task<string?> UploadAsync(byte[] data, string fileExtension, string contentType);
}
