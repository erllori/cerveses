using Microsoft.Extensions.DependencyInjection;

namespace AppCerveses.Shared.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra els serveis compartits (repositori local, sembra, cerca OFF). Cada host
    /// registra a més els seus serveis de plataforma: <c>ILocalStore</c>, <c>IPhotoStorage</c>,
    /// <c>IPhotoResolver</c>, <c>ISeedSource</c>, <c>IBarcodeScanner</c>.
    /// </summary>
    public static IServiceCollection AddAppCervesesCore(this IServiceCollection services)
    {
        services.AddScoped<LocalBeerRepository>();
        services.AddScoped<IBeerRepository>(sp => sp.GetRequiredService<LocalBeerRepository>());
        services.AddScoped<SeedImporter>();

        // Open Food Facts (cerca opcional per codi de barres, via internet)
        services.AddScoped(_ => new HttpClient());
        services.AddScoped<IBeerLookupService, OpenFoodFactsService>();

        services.AddScoped<CollectionCache>();
        return services;
    }
}
