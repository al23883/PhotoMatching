namespace Wornprint.Core.Domain;

/// <summary>Which of a team's kits a shirt is: Home, Away, Third, Goalkeeper...</summary>
public class KitType
{
    public int KitTypeId { get; set; }
    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    /// <summary>Created from a name typed on a shirt or found by an import rather than by an admin, and not yet checked.</summary>
    public bool NeedsReview { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<KitTypeAlias> Aliases { get; set; } = [];
}
