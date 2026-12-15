namespace Wornprint.Core.Domain;

/// <summary>A side that wears the shirts: a club, or a national team when <see cref="IsNational"/> is set.</summary>
public class Team
{
    public int TeamId { get; set; }
    public string Name { get; set; } = "";
    /// <summary>True for a national team, false for a club.</summary>
    public bool IsNational { get; set; }
    /// <summary>The club's country, or the country a national team represents. Null when unknown.</summary>
    public int? CountryId { get; set; }
    public Country? Country { get; set; }
    /// <summary>Primary and secondary kit colours (hex). Null when unknown; the UI then shows a neutral swatch.</summary>
    public string? Color1 { get; set; }
    public string? Color2 { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Created by an import rather than by an admin, and not yet checked.</summary>
    public bool NeedsReview { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<TeamAlias> Aliases { get; set; } = [];
}
