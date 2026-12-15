namespace Wornprint.Core.Domain;

/// <summary>A player named on a shirt-size record. Kept in its own table, not the dropdown values, as there can be thousands.</summary>
public class Player
{
    public int PlayerId { get; set; }
    public string Name { get; set; } = "";
    /// <summary>The name lower-cased, with accents and extra spaces removed, so "Luka Modrić" and "luka  modric" are one player.</summary>
    public string NormalizedName { get; set; } = "";
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
