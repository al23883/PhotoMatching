using System.Text.Json.Serialization;
using Wornprint.Core;

namespace Wornprint.Core.Domain;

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
    /// <summary>JSON <see cref="Vision.LandmarkSet"/>: logo, crest and sponsor boxes on the best front reference photo.</summary>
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

public enum FingerprintStatus { None, Building, Ready, Failed }

public class ShirtImage
{
    public int Id { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public string FilePath { get; set; } = "";
    public string OriginalFileName { get; set; } = "";
    public ShirtView View { get; set; }
    /// <summary>The photo the user picked as the shirt's thumbnail (at most one per shirt).</summary>
    public bool IsDefault { get; set; }
    public string? Notes { get; set; }
    public DateTime UploadedUtc { get; set; } = DateTime.UtcNow;
}

// Detail and Sleeve are no longer offered for new photos but are kept so photos already tagged with them still load.
public enum ShirtView { Front, Back, Left, Right, Detail, Sleeve, Collar, ClubBadge, ManufacturerLogo, Sponsor, LeftSleeve, RightSleeve }

/// <summary>
/// One identifying characteristic of the physical shirt. Built by the vision model from the
/// reference photos, and editable by a human (who can add features the model missed).
/// </summary>
public class ShirtFeature
{
    public int Id { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public FeatureCategory Category { get; set; }
    public Permanence Permanence { get; set; }
    /// <summary>Where on the shirt, described relative to fixed landmarks (seams, collar, badge, lettering).</summary>
    public string Region { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>1 = common to every shirt of this kit, 5 = effectively unique to this shirt.</summary>
    public int Distinctiveness { get; set; } = 3;
    /// <summary>Comma-separated <see cref="ShirtView"/> names the feature can be checked from.</summary>
    public string BestViews { get; set; } = "";
    public bool CreatedByUser { get; set; }
    public bool UserVerified { get; set; }
    public bool Disabled { get; set; }
    /// <summary>Replaced by a newer fingerprint but kept because earlier reports refer to it. Never used for matching.</summary>
    public bool Archived { get; set; }
    /// <summary>The reference photo (ShirtImage id) where the feature is clearest, and its box there ("x,y,w,h" in 0-1000).</summary>
    public int? RefImageId { get; set; }
    public string? RefBox { get; set; }
    /// <summary>
    /// Which of the grading spec's fixed comparison areas this feature belongs to. Null on features from before areas
    /// existed: <see cref="Matching.FeatureAreas.Of"/> then derives it from the category.
    /// </summary>
    public FeatureArea? Area { get; set; }
}

/// <summary>
/// The only areas the grading rules compare (spec section 3). Every area but <see cref="KitDesign"/> is unique (it can
/// identify one individual shirt); <see cref="FabricPattern"/> only when the pattern varies shirt to shirt, and
/// <see cref="MudAndStains"/> only on unwashed shirts. <see cref="NotCompared"/> holds details outside the list
/// (creases, collar wear...): they are shown to the examiner but never count towards or against a grade.
/// </summary>
public enum FeatureArea
{
    CrestPlacement, FrontSponsorPlacement, BackSponsorPlacement, SleeveSponsorAndPatchPlacement, NameAndNumberPrint,
    FabricPattern, RipsPullsAndHoles, DamagedOrPeelingPrint, MudAndStains, KitDesign, NotCompared,
}

public enum FeatureCategory
{
    NamePlacement, NumberPlacement, LetteringDefect, BadgeOrCrest, SponsorPrint, SleevePatch,
    PatternAlignment, SeamOrStitching, Crease, MudOrStain, DamageOrRepair, FabricWear, CollarOrCuff, Other,
}

/// <summary>
/// How long a feature lasts. This drives the scoring: a permanent feature that disagrees rules a photo out,
/// whereas mud that disagrees only says "probably a different match or a different minute".
/// </summary>
public enum Permanence
{
    /// <summary>Manufacturing / heat-press facts: name and number position, pattern alignment, stitching.</summary>
    Permanent,
    /// <summary>Lasts some time but can change: packaging creases, pilling, minor pulls.</summary>
    SemiPermanent,
    /// <summary>Only true for one match (or part of it): mud, grass stains, blood, sweat marks, fresh tears.</summary>
    MatchSpecific,
}

// ---------------------------------------------------------------------------
// Where the match photos come from (desktop folder now, Getty Images etc. later).
// ---------------------------------------------------------------------------

public class ImageLibrary
{
    public int Id { get; set; }
    /// <summary>The company the library belongs to.</summary>
    public int CompanyId { get; set; }
    /// <summary>The user who added this library.</summary>
    public string? OwnerId { get; set; }
    public string Name { get; set; } = "";
    public LibraryKind Kind { get; set; } = LibraryKind.Folder;
    /// <summary>Folder path for <see cref="LibraryKind.Folder"/>; search query / collection id for providers.</summary>
    public string Location { get; set; } = "";
    public DateTime? LastIndexedUtc { get; set; }
    public List<SourceImage> Images { get; set; } = [];
}

public enum LibraryKind { Folder, GettyImages }

public class SourceImage
{
    public int Id { get; set; }
    public int LibraryId { get; set; }
    [JsonIgnore] public ImageLibrary? Library { get; set; }
    /// <summary>Relative path for folders, the provider's asset id otherwise. Unique within a library.</summary>
    public string ExternalKey { get; set; } = "";
    /// <summary>Local file (folder images, or a provider image cached locally).</summary>
    public string FilePath { get; set; } = "";
    public string ContentHash { get; set; } = "";
    public string? Caption { get; set; }
    public string? EventName { get; set; }
    public DateOnly? EventDate { get; set; }
    public string? Credit { get; set; }
    /// <summary>Where the photo can be seen online (e.g. the agency's page), entered on the report. Reports that show
    /// links instead of photos list this.</summary>
    public string? Url { get; set; }
    public DateTime IndexedUtc { get; set; } = DateTime.UtcNow;
    public bool Missing { get; set; }
    /// <summary>
    /// A 64-bit picture fingerprint (difference hash): near-identical photos, such as a burst taken a second apart,
    /// have hashes only a few bits apart. Filled when the library is indexed.
    /// </summary>
    public long? PictureHash { get; set; }
}

// ---------------------------------------------------------------------------
// An investigation: one shirt checked against one library, producing a report.
// ---------------------------------------------------------------------------

public class InvestigationRun
{
    public int Id { get; set; }
    /// <summary>The company the run belongs to (always its shirt's company).</summary>
    public int CompanyId { get; set; }
    /// <summary>The user who started this run.</summary>
    public string? OwnerId { get; set; }
    public int ShirtId { get; set; }
    [JsonIgnore] public Shirt? Shirt { get; set; }
    public int LibraryId { get; set; }
    [JsonIgnore] public ImageLibrary? Library { get; set; }
    public RunStatus Status { get; set; } = RunStatus.Queued;
    public string? StatusMessage { get; set; }
    public int TotalImages { get; set; }
    public int ScannedImages { get; set; }
    public int CandidateCount { get; set; }
    public int ComparedCount { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public DateTime? StartedUtc { get; set; }
    public DateTime? FinishedUtc { get; set; }
    public string? Error { get; set; }
    /// <summary>JSON of <see cref="Vision.ReportResult"/>.</summary>
    public string? ReportJson { get; set; }
    /// <summary>
    /// The user's report builder choices (JSON, owned by the web app): which items go in the final report, renamed
    /// titles and rewritten text, extra provenance and the signature. Null until the builder is first saved.
    /// </summary>
    public string? ReportBuilderJson { get; set; }
    public long InputTokens { get; set; }
    public long OutputTokens { get; set; }

    /// <summary>
    /// Hash of everything the scan stage's answer depends on (shirt details, reference photos, prompt, model, effort).
    /// A later run with the same key reuses earlier scans of identical photos instead of paying for them again.
    /// </summary>
    public string? ScanKey { get; set; }
    /// <summary>Same idea for the comparison stage (adds the fingerprint features). Matching keys reuse comparisons.</summary>
    public string? CompareKey { get; set; }
    public int ReusedScans { get; set; }
    public int ReusedComparisons { get; set; }
    /// <summary>Economy mode: small-model batch scan and pre-screen, full comparison only for what survives.</summary>
    public bool Economy { get; set; }
    /// <summary>The main AI model chosen when the run was started (fingerprint, compare, report). Null = the configured default.</summary>
    public string? Model { get; set; }
    /// <summary>Started from scratch: nothing is reused from earlier runs; every photo is scanned and compared again.</summary>
    public bool FromScratch { get; set; }
    public int PrescreenedOut { get; set; }
    public int SleeveExcluded { get; set; }
    /// <summary>Photos that could not be scanned (so were not checked at all).</summary>
    public int FailedScans { get; set; }
    /// <summary>What this run cost in API usage (see <see cref="Pricing"/>).</summary>
    public decimal CostUsd { get; set; }
    /// <summary>Optional limit on what this run may spend; when reached, no more photos are scanned or compared.</summary>
    public decimal? CostCapUsd { get; set; }
    /// <summary>True when the run stopped early because it reached <see cref="CostCapUsd"/>.</summary>
    public bool CostCapReached { get; set; }

    public List<Sighting> Sightings { get; set; } = [];
}

public enum RunStatus { Queued, Fingerprinting, Scanning, Comparing, Reporting, Completed, Failed }

/// <summary>Records that a photo was scanned in a run (even if no players were found), so the scan can be reused.</summary>
public class ImageScan
{
    public int Id { get; set; }
    public int RunId { get; set; }
    [JsonIgnore] public InvestigationRun? Run { get; set; }
    public int SourceImageId { get; set; }
    [JsonIgnore] public SourceImage? SourceImage { get; set; }
    public string ContentHash { get; set; } = "";
    public bool Succeeded { get; set; }
    /// <summary>Why the scan failed, when it did.</summary>
    public string? Error { get; set; }
    /// <summary>Set when this scan was copied from an earlier run rather than paid for.</summary>
    public int? ReusedFromRunId { get; set; }
}

/// <summary>A player/shirt visible in a source image, found during the scan stage.</summary>
public class Sighting
{
    public int Id { get; set; }
    public int RunId { get; set; }
    [JsonIgnore] public InvestigationRun? Run { get; set; }
    public int SourceImageId { get; set; }
    public SourceImage? SourceImage { get; set; }
    public string PositionInFrame { get; set; } = "";
    public string? KitDescription { get; set; }
    public string? SquadNumber { get; set; }
    public string? NameOnBack { get; set; }
    public string ViewAngle { get; set; } = "";
    public int Visibility { get; set; }
    public string KitMatchesTarget { get; set; } = "";       // Yes / Possibly / No
    public string IdentityMatchesTarget { get; set; } = "";  // Yes / No / NotVisible
    public bool IsCandidate { get; set; }
    /// <summary>Box around the player's shirt in the photo ("x,y,w,h" in 0-1000), used for the close-up.</summary>
    public string? ShirtBox { get; set; }
    /// <summary>JSON <see cref="Vision.LandmarkSet"/>: logo, crest and sponsor boxes on this player's shirt in the photo.</summary>
    public string? LandmarksJson { get; set; }
    /// <summary>Match context read from the photo (teams, venue, scoreboard, weather...).</summary>
    public string? ContextClues { get; set; }
    public string? SleeveLength { get; set; }

    /// <summary>Economy pre-screen verdict (Likely / Possible / Unlikely) and its reason.</summary>
    public string? Prescreen { get; set; }
    public string? PrescreenReason { get; set; }

    [JsonIgnore] public Comparison? Comparison { get; set; }
}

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
    public string AngleAndConditions { get; set; } = "";
    public string Assessment { get; set; } = "";
    /// <summary>Plain-English list of why the scorer reached its verdict.</summary>
    public string ScoringExplanation { get; set; } = "";
    /// <summary>JSON array of extra marks seen in this photo that aren't in the fingerprint (e.g. fresh mud).</summary>
    public string AdditionalObservationsJson { get; set; } = "[]";
    public ReviewStatus Review { get; set; } = ReviewStatus.Unreviewed;
    public string? ReviewNote { get; set; }
    /// <summary>Who last confirmed or rejected this photo (display name and email), and when.</summary>
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedUtc { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<FeatureFinding> Findings { get; set; } = [];
}

public enum MatchVerdict { Match, ProbableMatch, Inconclusive, NotMatch }
public enum ReviewStatus { Unreviewed, Confirmed, Rejected }

public class FeatureFinding
{
    public int Id { get; set; }
    public int ComparisonId { get; set; }
    /// <summary>Economy pre-screen verdict (Likely / Possible / Unlikely) and its reason.</summary>
    public string? Prescreen { get; set; }
    public string? PrescreenReason { get; set; }

    [JsonIgnore] public Comparison? Comparison { get; set; }
    public int? ShirtFeatureId { get; set; }
    public ShirtFeature? ShirtFeature { get; set; }
    public FindingResult Result { get; set; }
    public string Certainty { get; set; } = "";  // Low / Medium / High
    public string Observation { get; set; } = "";
    public double Weight { get; set; }
    /// <summary>Where the feature was checked in the match photo ("x,y,w,h" in 0-1000), if the model located it.</summary>
    public string? MatchBox { get; set; }
    public bool Rejected { get; set; }
    /// <summary>
    /// The examiner's own answer for this feature (Match / NoMatch / CantSee), set on the results page. When set it
    /// replaces the AI's reading, and the grading rules run on it. Null = the AI's answer stands.
    /// </summary>
    public Matching.FeatureAnswer? ExaminerAnswer { get; set; }
}

public enum FindingResult { Consistent, Inconsistent, NotVisible }

// ---------------------------------------------------------------------------
// Admin-managed dropdown values (kit types, manufacturers, clubs and countries). Reference
// data only; code-coupled lists (feature categories, permanence, views) stay in code.
// ---------------------------------------------------------------------------

/// <summary>
/// The kinds of dropdown value. Stored as numbers, so <see cref="ClubCountry"/> (formerly "Club") keeps its rows:
/// it holds both clubs and national teams, told apart by <see cref="LookupValue.IsCountry"/>.
/// </summary>
public enum LookupKind { KitType, Manufacturer, ClubCountry }

public class LookupValue
{
    public int Id { get; set; }
    public LookupKind Kind { get; set; }
    public string Value { get; set; } = "";
    /// <summary>Primary/secondary kit colours, for clubs (hex). Null for other kinds.</summary>
    public string? Color1 { get; set; }
    public string? Color2 { get; set; }
    public int SortOrder { get; set; }
    /// <summary>For <see cref="LookupKind.ClubCountry"/>: true for a national team, false for a club.</summary>
    public bool IsCountry { get; set; }
}
