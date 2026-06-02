namespace AppCerveses.Shared.Services;

/// <summary>
/// Emmagatzematge clau-valor local i persistent, depenent de plataforma
/// (fitxer al host MAUI, localStorage al host Web).
/// </summary>
public interface ILocalStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
}
