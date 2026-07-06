namespace AppCerveses.Shared.Models;

/// <summary>Una cervesa del catàleg local.</summary>
public class Beer
{
    public long Id { get; set; }

    /// <summary>Codi de barres EAN. Opcional (el catàleg històric no en té).</summary>
    public string? Barcode { get; set; }

    /// <summary>Núm. de catàleg de l'Excel original.</summary>
    public int? SeqNum { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Brand { get; set; }
    public string? Style { get; set; }

    /// <summary>Graduació alcohòlica (% vol).</summary>
    public double? Abv { get; set; }

    /// <summary>Origen / país.</summary>
    public string? Country { get; set; }

    /// <summary>Tipus d'envàs: "llauna" o "botella".</summary>
    public string? Container { get; set; }

    /// <summary>Capacitat (cru, p.ex. "330 ML").</summary>
    public string? Capacity { get; set; }

    public string? Color { get; set; }

    /// <summary>Lloc de compra.</summary>
    public string? PurchasePlace { get; set; }

    /// <summary>Ubicació física dins la col·lecció.</summary>
    public string? StorageLocation { get; set; }

    /// <summary>Característiques (text imprès a l'ampolla).</summary>
    public string? Description { get; set; }

    /// <summary>Data de caducitat (text, format heterogeni).</summary>
    public string? ExpiryDate { get; set; }

    /// <summary>Data de compra (text, format heterogeni).</summary>
    public string? PurchaseDate { get; set; }

    /// <summary>Imatge provinent d'Open Food Facts (URL).</summary>
    public string? ImageUrl { get; set; }

    /// <summary>Notes lliures de l'usuari (OBSERVACIONS).</summary>
    public string? Notes { get; set; }

    /// <summary>Nom de fitxer de la foto del davant (resol via IPhotoResolver).</summary>
    public string? FrontPhotoUrl { get; set; }

    /// <summary>Nom de fitxer de la foto del darrere/xapa (resol via IPhotoResolver).</summary>
    public string? BackPhotoUrl { get; set; }

    /// <summary>Referència d'imatge principal (nom de fitxer o URL d'OFF).</summary>
    public string? DisplayImage => FrontPhotoUrl ?? ImageUrl;

    public DateTime CreatedAt { get; set; }
}
