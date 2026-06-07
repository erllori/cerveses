using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace AppCerveses.Shared.Models;

/// <summary>
/// Una cervesa del catàleg. La pertinença a la col·lecció és booleana:
/// si existeix una fila amb aquest <see cref="Barcode"/> per a l'usuari, "la tens".
/// </summary>
[Table("beers")]
public class Beer : BaseModel
{
    [PrimaryKey("id", false)]
    public long Id { get; set; }

    /// <summary>Codi de barres EAN. Opcional (el catàleg històric no en té). Únic per usuari quan hi és.</summary>
    [Column("barcode")]
    public string? Barcode { get; set; }

    /// <summary>Núm. de catàleg de l'Excel original. Identifica la fila a l'import.</summary>
    [Column("seq_num")]
    public int? SeqNum { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("brand")]
    public string? Brand { get; set; }

    [Column("style")]
    public string? Style { get; set; }

    /// <summary>Graduació alcohòlica (% vol).</summary>
    [Column("abv")]
    public double? Abv { get; set; }

    /// <summary>Origen / país.</summary>
    [Column("country")]
    public string? Country { get; set; }

    /// <summary>Tipus d'envàs normalitzat: "llauna" o "botella".</summary>
    [Column("container")]
    public string? Container { get; set; }

    /// <summary>Capacitat (cru, p.ex. "330 ML").</summary>
    [Column("capacity")]
    public string? Capacity { get; set; }

    [Column("color")]
    public string? Color { get; set; }

    /// <summary>Lloc de compra.</summary>
    [Column("purchase_place")]
    public string? PurchasePlace { get; set; }

    /// <summary>Ubicació física dins la col·lecció.</summary>
    [Column("storage_location")]
    public string? StorageLocation { get; set; }

    /// <summary>Característiques (text imprès a l'ampolla).</summary>
    [Column("description")]
    public string? Description { get; set; }

    /// <summary>Data de caducitat (text, format heterogeni).</summary>
    [Column("expiry_date")]
    public string? ExpiryDate { get; set; }

    /// <summary>Data de compra (text, format heterogeni).</summary>
    [Column("purchase_date")]
    public string? PurchaseDate { get; set; }

    /// <summary>Imatge provinent d'Open Food Facts.</summary>
    [Column("image_url")]
    public string? ImageUrl { get; set; }

    /// <summary>Notes lliures de l'usuari (OBSERVACIONS).</summary>
    [Column("notes")]
    public string? Notes { get; set; }

    /// <summary>Foto pròpia pujada a Supabase Storage des de l'app.</summary>
    [Column("photo_url")]
    public string? PhotoUrl { get; set; }

    /// <summary>Foto del davant (catàleg).</summary>
    [Column("front_photo_url")]
    public string? FrontPhotoUrl { get; set; }

    /// <summary>Foto del darrere o de la xapa (catàleg).</summary>
    [Column("back_photo_url")]
    public string? BackPhotoUrl { get; set; }

    /// <summary>Imatge principal a mostrar, amb ordre de preferència.</summary>
    public string? DisplayImage => FrontPhotoUrl ?? PhotoUrl ?? ImageUrl;

    [Column("user_id")]
    public Guid? UserId { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}
