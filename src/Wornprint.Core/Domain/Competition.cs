namespace Wornprint.Core.Domain;

/// <summary>A league, cup or tournament.</summary>
public class Competition
{
    public int CompetitionId { get; set; }
    public string Name { get; set; } = "";
    /// <summary>The country the competition is played in. Null for international competitions and when unknown.</summary>
    public int? CountryId { get; set; }
    public Country? Country { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Created by an import rather than by an admin, and not yet checked.</summary>
    public bool NeedsReview { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<CompetitionAlias> Aliases { get; set; } = [];
}
