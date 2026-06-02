using AppCerveses.Shared.Services;
using Microsoft.JSInterop;

namespace AppCerveses.Web.Services;

/// <summary>Emmagatzematge local basat en <c>localStorage</c> del navegador.</summary>
public class WebLocalStore : ILocalStore
{
    private readonly IJSRuntime _js;

    public WebLocalStore(IJSRuntime js) => _js = js;

    public async Task<string?> GetAsync(string key)
    {
        try
        {
            return await _js.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (InvalidOperationException)
        {
            // Durant el prerender encara no hi ha JS disponible.
            return null;
        }
    }

    public async Task SetAsync(string key, string value)
    {
        try
        {
            await _js.InvokeVoidAsync("localStorage.setItem", key, value);
        }
        catch (InvalidOperationException)
        {
            // Prerender: ho ignorem; es desarà en la fase interactiva.
        }
    }
}
