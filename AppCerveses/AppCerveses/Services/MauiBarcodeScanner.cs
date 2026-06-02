using AppCerveses.Shared.Services;

namespace AppCerveses.Services;

/// <summary>Escaneig de codis de barres natiu (ZXing.Net.Maui) per al host MAUI.</summary>
public class MauiBarcodeScanner : IBarcodeScanner
{
    public bool IsSupported => true;

    public async Task<string?> ScanAsync()
    {
        var status = await Permissions.RequestAsync<Permissions.Camera>();
        if (status != PermissionStatus.Granted)
            return null;

        var navigation = GetNavigation();
        if (navigation is null)
            return null;

        var page = new ScanPage();
        await navigation.PushModalAsync(page);
        try
        {
            return await page.ResultTask;
        }
        finally
        {
            await navigation.PopModalAsync();
        }
    }

    private static INavigation? GetNavigation()
    {
        var page = Application.Current?.Windows.FirstOrDefault()?.Page;
        return page?.Navigation;
    }
}
