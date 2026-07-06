namespace AppCerveses.Shared.Services;

/// <summary>Resol una referència de foto (nom de fitxer o URL) a una cadena pintable a &lt;img src&gt;.</summary>
public interface IPhotoResolver
{
    Task<string?> ToDataUriAsync(string? reference);
}
