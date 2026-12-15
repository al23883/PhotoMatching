namespace Wornprint.Core.Domain;

/// <summary>
/// A country as a place: what clubs and competitions belong to. Its national side is a separate <see cref="Team"/>
/// (with <see cref="Team.IsNational"/> set) that points back here.
/// </summary>
public class Country
{
    public int CountryId { get; set; }
    public string Name { get; set; } = "";
    /// <summary>ISO 3166-1 alpha-2 or alpha-3 code ("GB", "ENG" for the home nations), for flags. Null when not set.</summary>
    public string? IsoCode { get; set; }
    public int SortOrder { get; set; }
    /// <summary>Created by an import rather than by an admin, and not yet checked.</summary>
    public bool NeedsReview { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<CountryAlias> Aliases { get; set; } = [];
}
