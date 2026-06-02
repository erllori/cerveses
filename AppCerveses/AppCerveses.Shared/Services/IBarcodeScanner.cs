namespace AppCerveses.Shared.Services;

/// <summary>
/// Escaneig d'un codi de barres amb la càmera. La implementació depèn de la
/// plataforma: nativa al host MAUI, basada en navegador al host Web.
/// </summary>
public interface IBarcodeScanner
{
    /// <summary>Indica si aquesta plataforma pot escanejar amb càmera.</summary>
    bool IsSupported { get; }

    /// <summary>
    /// Obre la càmera i retorna el codi de barres llegit, o <c>null</c> si
    /// l'usuari cancel·la o la plataforma no ho suporta.
    /// </summary>
    Task<string?> ScanAsync();
}

/// <summary>Implementació per defecte que no suporta escaneig (p.ex. host Web sense càmera).</summary>
public sealed class NullBarcodeScanner : IBarcodeScanner
{
    public bool IsSupported => false;
    public Task<string?> ScanAsync() => Task.FromResult<string?>(null);
}
