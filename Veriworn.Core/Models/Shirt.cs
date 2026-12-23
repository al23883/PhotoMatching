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
    /// <summary>What the AI should look for on this shirt, in the examiner's words. Required; sent with every AI step.</summary>
    public string? Notes { get; set; }
    /// <summary>No longer used: the Match On choices from before <see cref="Notes"/> took over. Kept so older choices aren't lost.</summary>
    public string? MatchOn { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public FingerprintStatus FingerprintStatus { get; set; } = FingerprintStatus.None;
    public DateTime? FingerprintUtc { get; set; }
    /// <summary>When a photo of the shirt was last added or removed (not cropped or turned: its boxes move with it).</summary>
    public DateTime? PhotosChangedUtc { get; set; }
    /// <summary>The shirt was analysed, and its photos have changed since: its details may not fit the photos it has now.</summary>
    public bool PhotosChanged => FingerprintStatus == FingerprintStatus.Ready && PhotosChangedUtc > FingerprintUtc;
    /// <summary>What the AI was asked to look for (<see cref="Notes"/>) when the shirt was last analysed.</summary>
    public string? FingerprintNotes { get; set; }
    /// <summary>The shirt was analysed with something else (or nothing) to look for: its details don't come from <see cref="Notes"/> yet.</summary>
    public bool NotesChanged => FingerprintStatus == FingerprintStatus.Ready && !string.IsNullOrWhiteSpace(Notes) && Notes.Trim() != FingerprintNotes?.Trim();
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

    // Who the shirt is being checked for. Asked for first in the setup; blank on shirts from before it was. Never sent to the AI or shown on the report.
    public string? CustomerFirstName { get; set; }
    public string? CustomerSurname { get; set; }
    public string? CustomerEmail { get; set; }
    public string? CustomerPhone { get; set; }
    /// <summary>The whole postal address, one line per row.</summary>
    public string? CustomerAddress { get; set; }

    public List<ShirtImage> Images { get; set; } = [];
    public List<ShirtFeature> Features { get; set; } = [];
}
