using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>Cerca dades de cerveses a Open Food Facts (API gratuïta i oberta).</summary>
public class OpenFoodFactsService : IBeerLookupService
{
    private readonly HttpClient _http;

    public OpenFoodFactsService(HttpClient http)
    {
        _http = http;
        if (!_http.DefaultRequestHeaders.UserAgent.Any())
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("AppCerveses/1.0 (colleccio personal de cerveses)");
    }

    public async Task<Beer?> LookupAsync(string barcode)
    {
        var url = $"https://world.openfoodfacts.org/api/v2/product/{Uri.EscapeDataString(barcode)}.json"
                  + "?fields=product_name,brands,categories,image_url,countries,nutriments";
        try
        {
            var response = await _http.GetFromJsonAsync<OffResponse>(url);
            if (response?.Status != 1 || response.Product is null)
                return null;

            var p = response.Product;
            return new Beer
            {
                Barcode = barcode,
                Name = string.IsNullOrWhiteSpace(p.ProductName) ? string.Empty : p.ProductName!,
                Brand = NullIfEmpty(p.Brands),
                Style = FirstCategory(p.Categories),
                Country = NullIfEmpty(p.Countries),
                ImageUrl = NullIfEmpty(p.ImageUrl),
                Abv = ParseAbv(p.Nutriments),
            };
        }
        catch
        {
            // Sense connexió o resposta inesperada: tractem-ho com a "no trobat".
            return null;
        }
    }

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static string? FirstCategory(string? categories)
    {
        if (string.IsNullOrWhiteSpace(categories)) return null;
        var last = categories.Split(',').Select(c => c.Trim()).LastOrDefault(c => c.Length > 0);
        return string.IsNullOrEmpty(last) ? null : last;
    }

    private static double? ParseAbv(Dictionary<string, JsonElement>? nutriments)
    {
        if (nutriments is null) return null;
        foreach (var key in new[] { "alcohol_value", "alcohol_100g", "alcohol" })
        {
            if (!nutriments.TryGetValue(key, out var el)) continue;
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDouble(out var d)) return d;
            if (el.ValueKind == JsonValueKind.String && double.TryParse(el.GetString(), out var ds)) return ds;
        }
        return null;
    }

    private sealed class OffResponse
    {
        [JsonPropertyName("status")] public int Status { get; set; }
        [JsonPropertyName("product")] public OffProduct? Product { get; set; }
    }

    private sealed class OffProduct
    {
        [JsonPropertyName("product_name")] public string? ProductName { get; set; }
        [JsonPropertyName("brands")] public string? Brands { get; set; }
        [JsonPropertyName("categories")] public string? Categories { get; set; }
        [JsonPropertyName("image_url")] public string? ImageUrl { get; set; }
        [JsonPropertyName("countries")] public string? Countries { get; set; }
        [JsonPropertyName("nutriments")] public Dictionary<string, JsonElement>? Nutriments { get; set; }
    }
}
