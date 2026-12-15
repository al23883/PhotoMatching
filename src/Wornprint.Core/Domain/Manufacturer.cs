namespace Wornprint.Core.Domain;

/// <summary>A kit maker, e.g. adidas or Umbro.</summary>
public class Manufacturer
{
    public int ManufacturerId { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    /// <summary>Created by an import rather than by an admin, and not yet checked.</summary>
    public bool NeedsReview { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<ManufacturerAlias> Aliases { get; set; } = [];
}
