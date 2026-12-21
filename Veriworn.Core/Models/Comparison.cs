using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>The detailed reference-vs-photo comparison of one candidate sighting.</summary>
public class Comparison
{
    public int Id { get; set; }
    public int SightingId { get; set; }
    [JsonIgnore] public Sighting? Sighting { get; set; }
    public MatchVerdict Verdict { get; set; }
    /// <summary>0-100, computed in code from the feature findings (see EvidenceScorer), not taken from the model.</summary>
    public int Score { get; set; }
    public string ModelConfidence { get; set; } = "";
    /// <summary>Whether the comparison confirmed the target player/kit is in the photo. Kept so verdicts can be re-scored.</summary>
    public bool SightingConfirmed { get; set; } = true;
    /// <summary>Sleeve length of the reference shirt as the comparison read it: "Short", "Long" or "Unknown".</summary>
    public string? ReferenceSleeveLength { get; set; }
    /// <summary>Sleeve length of the shirt on the player in the match photo: "Short", "ShortWithBaseLayer", "Long" or "Unknown".</summary>
    public string? ObservedSleeveLength { get; set; }
    /// <summary>Whether the shirt's own front photos show a Remembrance poppy: "Yes", "No" or "Unsure"; null when it was never asked.</summary>
    public string? PoppyOnShirt { get; set; }
    /// <summary>Whether the shirt in the match photo has one: "Yes", "No" or "Unsure"; null when it was never asked.</summary>
    public string? PoppyInPhoto { get; set; }
    public string AngleAndConditions { get; set; } = "";
    public string Assessment { get; set; } = "";
    /// <summary>Plain-English list of why the scorer reached its verdict.</summary>
    public string ScoringExplanation { get; set; } = "";
    /// <summary>JSON array of extra marks seen in this photo that aren't in the fingerprint (e.g. fresh mud).</summary>
    public string AdditionalObservationsJson { get; set; } = "[]";
    /// <summary>The view picked for the photo when it was compared (<see cref="SourceImage.View"/>): a later run can only reuse this
    /// comparison while the photo still has a view of the same side.</summary>
    public ShirtView? ComparedView { get; set; }
    public ReviewStatus Review { get; set; } = ReviewStatus.Unreviewed;
    public string? ReviewNote { get; set; }
    /// <summary>Who last confirmed or rejected this photo (display name and email), and when.</summary>
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedUtc { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<FeatureFinding> Findings { get; set; } = [];
}
