using AppCerveses.Shared.Config;
using Microsoft.Extensions.DependencyInjection;
using Supabase;

namespace AppCerveses.Shared.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registra els serveis compartits (client Supabase, auth, repositori) usats
    /// per tots els hosts (MAUI i Web). Cada host registra a més els seus serveis
    /// dependents de plataforma (p.ex. <c>IBarcodeScanner</c>).
    /// </summary>
    public static IServiceCollection AddAppCervesesCore(this IServiceCollection services)
    {
        services.AddScoped(_ =>
        {
            var options = new SupabaseOptions
            {
                AutoConnectRealtime = false,
                AutoRefreshToken = true,
            };
            return new Supabase.Client(AppConfig.SupabaseUrl, AppConfig.SupabaseAnonKey, options);
        });

        services.AddScoped<IAuthService, SupabaseAuthService>();
        services.AddScoped<IBeerRepository, SupabaseBeerRepository>();
        services.AddScoped<IPhotoStorage, SupabasePhotoStorage>();

        // Open Food Facts (cerca de dades de cervesa per codi de barres)
        services.AddScoped(_ => new HttpClient());
        services.AddScoped<IBeerLookupService, OpenFoodFactsService>();

        // Cau é local de la col·lecció (necessita un ILocalStore registrat per cada host)
        services.AddScoped<CollectionCache>();

        return services;
    }
}
