using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>The size of a shirt a player wore: who, what size, for which team, in which competition and game, and when.</summary>
public class PlayerShirtSize
{
    public int SizeId { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    /// <summary>As written on the label or in the source, e.g. "M", "L", "XL", "176".</summary>
    public string Size { get; set; } = "";
    /// <summary>A club or national team: a <see cref="LookupKind.ClubCountry"/> dropdown value.</summary>
    public int? TeamId { get; set; }
    public LookupValue? Team { get; set; }
    /// <summary>A <see cref="LookupKind.Competition"/> dropdown value.</summary>
    public int? CompetitionId { get; set; }
    public LookupValue? Competition { get; set; }
    /// <summary>The match, e.g. "Arsenal - Aston Villa".</summary>
    public string? Game { get; set; }
    /// <summary>The round or stage of the competition, e.g. "4th Round".</summary>
    public string? Stage { get; set; }
    /// <summary>e.g. "2011/2012".</summary>
    public string? Season { get; set; }
    public DateOnly? Date { get; set; }
    public int SourceId { get; set; }
    public DataSource Source { get; set; } = null!;
    public string? SourceUrl { get; set; }
    /// <summary>Identifies the record within its source (the site's product id), so fetching the page again updates rather than duplicates it.</summary>
    public string SourceKey { get; set; } = "";
    /// <summary>The spider run that last wrote this record.</summary>
    public int? RunId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedUtc { get; set; } = DateTime.UtcNow;
}
