using Microsoft.Extensions.Logging;
using AppCerveses.Shared.Services;
using AppCerveses.Services;

namespace AppCerveses;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        // Add device-specific services used by the AppCerveses.Shared project
        builder.Services.AddSingleton<IFormFactor, FormFactor>();

        // Serveis compartits (Supabase, auth, repositori)
        builder.Services.AddAppCervesesCore();

        builder.Services.AddMauiBlazorWebView();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
