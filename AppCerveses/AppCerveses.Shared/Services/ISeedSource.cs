namespace AppCerveses.Shared.Services;

/// <summary>Font de la col·lecció sembrada empaquetada amb l'app (depèn de plataforma).</summary>
public interface ISeedSource
{
    /// <summary>Retorna el JSON de la col·lecció de sembra, o <c>null</c> si no n'hi ha.</summary>
    Task<string?> ReadCollectionJsonAsync();
}
