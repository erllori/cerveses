using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Cerca dades d'una cervesa per codi de barres en una font externa.</summary>
public interface IBeerLookupService
{
    /// <summary>
    /// Retorna una cervesa pre-omplerta amb les dades trobades, o <c>null</c>
    /// si la font no coneix aquest codi de barres.
    /// </summary>
    Task<Beer?> LookupAsync(string barcode);
}
