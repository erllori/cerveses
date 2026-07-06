using Microsoft.Extensions.Logging;
using AppCerveses.Shared.Services;
using AppCerveses.Services;
using ZXing.Net.Maui.Controls;

namespace AppCerveses;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseBarcodeReader()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Add device-specific services used by the AppCerveses.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();

        // Serveis compartits (magatzem local, fotos, cerca OFF)
        builder.Services.AddAppCervesesCore();

        // MAUI: escaneig natiu amb càmera (ZXing.Net.Maui)
        builder.Services.AddSingleton<IBarcodeScanner, MauiBarcodeScanner>();

        // MAUI: magatzem local en fitxers + fotos + sembra empaquetada
        builder.Services.AddSingleton<ILocalStore, MauiLocalStore>();
        builder.Services.AddScoped<IPhotoStorage, LocalPhotoStorage>();
        builder.Services.AddScoped<IPhotoResolver, PhotoResolver>();
        builder.Services.AddScoped<ISeedSource, MauiSeedSource>();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        // La sembra inicial la fa LocalBeerRepository al primer accés a les dades.
        return builder.Build();
    }
}
