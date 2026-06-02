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

        // Serveis compartits (Supabase, auth, repositori)
        builder.Services.AddAppCervesesCore();

        // MAUI: escaneig natiu amb càmera (ZXing.Net.Maui)
        builder.Services.AddSingleton<IBarcodeScanner, MauiBarcodeScanner>();

        // MAUI: cau é local en fitxers
        builder.Services.AddSingleton<ILocalStore, MauiLocalStore>();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
