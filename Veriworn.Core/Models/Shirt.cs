using System.Text.Json.Serialization;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;

namespace Veriworn.Core.Models;

// ---------------------------------------------------------------------------
// The shirt under investigation and its reference photos.
// ---------------------------------------------------------------------------

/// <summary>A physical shirt we want to photo-match against match photography.</summary>
public class Shirt
{
    public int Id { get; set; }
    /// <summary>The company the shirt belongs to. Everyone in the company can see and work on it.</summary>
    public int CompanyId { get; set; }
    /// <summary>The user who added this shirt.</summary>
    public string? OwnerId { get; set; }
    public string Title { get; set; } = "";
    /// <summary>The club, or the country when <see cref="IsCountry"/> is set.</summary>
    public string? Club { get; set; }
    /// <summary>True for a national team (country) shirt, false for a club shirt.</summary>
    public bool IsCountry { get; set; }
    public string? Season { get; set; }
    public string? KitType { get; set; }          // Home / Away / Third / GK / Cup...
    public string? Manufacturer { get; set; }
    public string? PlayerName { get; set; }
    public string? SquadNumber { get; set; }
    public string? NameOnBack { get; set; }
    public string? Notes { get; set; }
    /// <summary>
    /// Comma-separated <see cref="MatchTargets"/> keys: the kinds of identifying detail the examiner
    /// has asked the fingerprint stage to concentrate on. Null/empty means weigh everything evenly.
    /// </summary>
    public string? MatchOn { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public FingerprintStatus FingerprintStatus { get; set; } = FingerprintStatus.None;
    public DateTime? FingerprintUtc { get; set; }
    public string? FingerprintSummary { get; set; }
    public string? FingerprintError { get; set; }
    /// <summary>The kit as the model identified it from the reference photos. Trusted over the typed details for searching.</summary>
    public string? ObservedKit { get; set; }
    /// <summary>JSON <c>LandmarkSet</c>: logo, crest and sponsor boxes on the best front reference photo.</summary>
    public string? LandmarksJson { get; set; }
    public string? SleeveLength { get; set; }
    /// <summary>
    /// Whether the kit's printed or woven pattern falls differently on every shirt (camouflage, sublimated designs).
    /// Only then do fabric-pattern features count as unique (grading spec section 3).
    /// </summary>
    public bool PatternVaries { get; set; } = true;
    /// <summary>
    /// How the authentication report shows its matched photos: false shows the photos themselves, true lists the link
    /// entered for each photo (<see cref="SourceImage.Url"/>) instead, so no photo is reproduced in the report.
    /// </summary>
    public bool ReportPhotosAsLinks { get; set; }

    public List<ShirtImage> Images { get; set; } = [];
    public List<ShirtFeature> Features { get; set; } = [];
}
