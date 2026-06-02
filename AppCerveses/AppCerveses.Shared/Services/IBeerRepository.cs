using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Accés a la col·lecció de cerveses de l'usuari a Supabase.</summary>
public interface IBeerRepository
{
    Task<List<Beer>> GetAllAsync();

    Task<Beer?> GetByIdAsync(long id);

    /// <summary>Retorna la cervesa amb aquest codi de barres, o <c>null</c> si no la tens.</summary>
    Task<Beer?> GetByBarcodeAsync(string barcode);

    Task<Beer> AddAsync(Beer beer);
    Task<Beer> UpdateAsync(Beer beer);
    Task DeleteAsync(long id);
}
