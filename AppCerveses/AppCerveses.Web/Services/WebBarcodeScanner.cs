using AppCerveses.Shared.Services;
using Microsoft.JSInterop;

namespace AppCerveses.Web.Services;

/// <summary>
/// Escaneig de codis de barres al navegador via l'API BarcodeDetector (best-effort).
/// Si el navegador no ho suporta, l'usuari pot introduir el codi manualment.
/// </summary>
public class WebBarcodeScanner : IBarcodeScanner
{
    private readonly IJSRuntime _js;

    public WebBarcodeScanner(IJSRuntime js) => _js = js;

    public bool IsSupported => true;

    public async Task<string?> ScanAsync()
    {
        try
        {
            await using var module = await _js.InvokeAsync<IJSObjectReference>(
                "import", "./_content/AppCerveses.Shared/barcode.js");
            return await module.InvokeAsync<string?>("scan");
        }
        catch
        {
            return null;
        }
    }
}
