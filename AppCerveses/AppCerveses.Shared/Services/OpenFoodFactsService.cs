using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AppCerveses.Shared.Models;

namespace AppCerveses.Shared.Services;

/// <summary>
/// Cerca dades de cerveses combinant dues fonts obertes i gratuïtes:
/// Open Food Facts i el seu projecte germà Open Beer Facts (especialitzat
/// en cerveses). Consulta totes dues en paral·lel i fusiona els resultats,
/// omplint cada camp buit amb el que tingui l'altra font.
/// </summary>
public class OpenFoodFactsService : IBeerLookupService
{
    private const string OpenFoodFactsHost = "world.openfoodfacts.org";
    private const string OpenBeerFactsHost = "world.openbeerfacts.org";

    private const string Fields =
        "product_name,product_name_ca,product_name_es,generic_name,brands,categories,image_url,image_front_url,countries,nutriments";

    private readonly HttpClient _http;

    public OpenFoodFactsService(HttpClient http)
    {
        _http = http;
        if (!_http.DefaultRequestHeaders.UserAgent.Any())
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("AppCerveses/1.0 (colleccio personal de cerveses)");
    }

    public async Task<Beer?> LookupAsync(string barcode)
    {
        // Open Food Facts com a primària; Open Beer Facts per completar buits.
        var results = await Task.WhenAll(
            FetchAsync(OpenFoodFactsHost, barcode),
            FetchAsync(OpenBeerFactsHost, barcode));

        var primary = results[0];
        var secondary = results[1];

        if (primary is null && secondary is null) return null;
        if (primary is null) { secondary!.Barcode = barcode; return secondary; }

        if (secondary is not null) FillGaps(primary, secondary);
        primary.Barcode = barcode;
        return primary;
    }

    /// <summary>Consulta una font Open*Facts i mapeja la resposta a un <see cref="Beer"/>.</summary>
    private async Task<Beer?> FetchAsync(string host, string barcode)
    {
        var url = $"https://{host}/api/v2/product/{Uri.EscapeDataString(barcode)}.json?fields={Fields}";
        try
        {
            var response = await _http.GetFromJsonAsync<OffResponse>(url);
            if (response?.Status != 1 || response.Product is null) return null;

            var p = response.Product;
            return new Beer
            {
                Barcode = barcode,
                Name = PickName(p) ?? string.Empty,
                Brand = NullIfEmpty(p.Brands),
                Style = FirstCategory(p.Categories),
                Country = NullIfEmpty(p.Countries),
                ImageUrl = NullIfEmpty(p.ImageUrl) ?? NullIfEmpty(p.ImageFrontUrl),
                Abv = ParseAbv(p.Nutriments),
            };
        }
        catch
        {
            // Sense connexió o resposta inesperada: aquesta font no aporta res.
            return null;
        }
    }

    /// <summary>Omple els camps buits de <paramref name="target"/> amb els de <paramref name="other"/>.</summary>
    private static void FillGaps(Beer target, Beer other)
    {
        if (string.IsNullOrWhiteSpace(target.Name)) target.Name = other.Name;
        target.Brand ??= other.Brand;
        target.Style ??= other.Style;
        target.Country ??= other.Country;
        target.ImageUrl ??= other.ImageUrl;
        target.Abv ??= other.Abv;
    }

    private static string? PickName(OffProduct p) =>
        NullIfEmpty(p.ProductName)
        ?? NullIfEmpty(p.ProductNameCa)
        ?? NullIfEmpty(p.ProductNameEs)
        ?? NullIfEmpty(p.GenericName);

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
        [JsonPropertyName("product_name_ca")] public string? ProductNameCa { get; set; }
        [JsonPropertyName("product_name_es")] public string? ProductNameEs { get; set; }
        [JsonPropertyName("generic_name")] public string? GenericName { get; set; }
        [JsonPropertyName("brands")] public string? Brands { get; set; }
        [JsonPropertyName("categories")] public string? Categories { get; set; }
        [JsonPropertyName("image_url")] public string? ImageUrl { get; set; }
        [JsonPropertyName("image_front_url")] public string? ImageFrontUrl { get; set; }
        [JsonPropertyName("countries")] public string? Countries { get; set; }
        [JsonPropertyName("nutriments")] public Dictionary<string, JsonElement>? Nutriments { get; set; }
    }
}
