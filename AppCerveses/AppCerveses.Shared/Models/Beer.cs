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
    [Column("id")]
    public long Id { get; set; }

    /// <summary>Codi de barres EAN. Únic per usuari.</summary>
    [Column("barcode")]
    public string Barcode { get; set; } = string.Empty;

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    [Column("brand")]
    public string? Brand { get; set; }

    [Column("style")]
    public string? Style { get; set; }

    /// <summary>Graduació alcohòlica (% vol).</summary>
    [Column("abv")]
    public double? Abv { get; set; }

    [Column("country")]
    public string? Country { get; set; }

    /// <summary>Imatge provinent d'Open Food Facts.</summary>
    [Column("image_url")]
    public string? ImageUrl { get; set; }

    /// <summary>Notes lliures de l'usuari.</summary>
    [Column("notes")]
    public string? Notes { get; set; }

    /// <summary>Foto pròpia pujada a Supabase Storage.</summary>
    [Column("photo_url")]
    public string? PhotoUrl { get; set; }

    [Column("user_id")]
    public Guid? UserId { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
}
