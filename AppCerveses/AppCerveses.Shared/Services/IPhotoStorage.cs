namespace AppCerveses.Shared.Services;

/// <summary>Puja fotos pròpies de cerveses a Supabase Storage.</summary>
public interface IPhotoStorage
{
    /// <summary>
    /// Puja una imatge i retorna la URL pública per mostrar-la, o <c>null</c> si falla.
    /// </summary>
    Task<string?> UploadAsync(byte[] data, string fileExtension, string contentType);
}
