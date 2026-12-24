using System.Text.Json.Serialization;
using Veriworn.Core.Enum;

namespace Veriworn.Services.Grading;

/// <summary>
/// The fixed answers entered by the person physically inspecting the shirt, before grading (spec sections 1 and 2).
/// The grade comes only from these answers and the photo-match results; nothing here is free scoring.
/// Null means "not answered yet": a shirt can't be graded until every required answer is given.
/// </summary>
public sealed record GradingAnswers
{
    /// <summary>The seven pre-checks (spec section 2). Every one must be answered.</summary>
    public Dictionary<PreCheck, YesNoCantTell> PreChecks { get; init; } = [];

    /// <summary>
    /// The examiner found no game that matches on the results page and goes on without a photo match: the shirt is
    /// graded on its wear and provenance (8 and below). Confirming a game later still counts.
    /// </summary>
    public bool NoPhotoMatch { get; init; }

    /// <summary>
    /// Graded by hand: for shirts with no match photos to search, such as older ones. No photo match is looked for, and
    /// the examiner sets the grade (<see cref="ManualGrade"/>) and says what it is based on (<see cref="ManualReason"/>).
    /// The report and certificate say so. Only for full authentication.
    /// </summary>
    public bool Manual { get; init; }
    public Grade? ManualGrade { get; init; }
    /// <summary>The examiner failed the shirt instead of grading it: no grade, report or certificate, like any other fail.</summary>
    public bool ManualFailed { get; init; }
    /// <summary>What the grade (or the fail) is based on, in the examiner's words. Printed on the report as its key evidence.</summary>
    public string? ManualReason { get; init; }
    /// <summary>Photos and links that back the grade up, printed in the report.</summary>
    public List<ManualEvidence> ManualEvidence { get; init; } = [];
    [JsonIgnore] public bool IsManual => Manual && Service == ReportService.Full;
    [JsonIgnore] public bool IsManualFail => IsManual && ManualFailed;

    /// <summary>Decided by the inspector, never by the AI.</summary>
    public bool? Washed { get; init; }

    /// <summary>The documents supplied. None means "not documented", whatever the customer says.</summary>
    public List<ProvenanceDocument> ProvenanceDocuments { get; init; } = [];
    /// <summary>The inspector confirmed no documents were supplied (so the provenance question is answered, not skipped). Cleared when any document is ticked.</summary>
    public bool NoProvenanceDocuments { get; init; }
    /// <summary>The documents link the shirt to a specific game (needed for grade 6, Match issued).</summary>
    public bool ProvenanceLinksGame { get; init; }
    /// <summary>The game the documents link it to, as "Home v Away".</summary>
    public string? ProvenanceGame { get; init; }
    /// <summary>No means the customer's provenance doesn't fit the evidence: human review.</summary>
    public YesNoCantTell? ProvenanceFitsEvidence { get; init; }
    public string? ProvenanceNotes { get; init; }

    /// <summary>Changes made after the match (replaced patch, reprinted name or number, repaired seam). Always disclosed.</summary>
    public List<string> Alterations { get; init; } = [];

    public WearEvidence? Wear { get; init; }
    /// <summary>A confirmed player-spec shirt, correct for the player and season.</summary>
    public YesNoCantTell? PlayerSpec { get; init; }
    /// <summary>Genuine shirt with correct details. No = reproduction, fake, or altered to mislead (grade 1).</summary>
    public YesNoCantTell? Genuine { get; init; }

    /// <summary>Details found that don't fit the claimed season, game or player, beyond the pre-checks (e.g. wrong patch).</summary>
    public List<string> Inconsistencies { get; init; } = [];

    /// <summary>
    /// Whether the game the shirt was worn in is known (Game Details). Null = not answered yet. No = no declared game
    /// (its name and date are cleared); the shirt is still photo-matched against every game in the results.
    /// </summary>
    public bool? GameKnown { get; init; }

    /// <summary>The game the customer says the shirt was worn in, if any, as the photo library labels it.</summary>
    public string? DeclaredGame { get; init; }
    /// <summary>The date of that game, as yyyy-MM-dd (from the calendar on the questionnaire).</summary>
    public string? DeclaredGameDate { get; init; }

    /// <summary>
    /// Full authentication (graded report), the quick opinion (written opinion only: no grade, no COA, no paid photos), or
    /// a signature-only check (the signature is graded AUTHENTIC when it passes; the shirt itself isn't graded).
    /// </summary>
    public ReportService Service { get; init; } = ReportService.Full;

    /// <summary>The shirt carries a signature. Null until the inspector answers (required: there is no default).</summary>
    public bool? Signed { get; init; }
    /// <summary>The customer paid for the signature to be authenticated.</summary>
    public bool SignatureAddOn { get; init; }
    /// <summary>The signature authenticator's decision (AuthenticPhotoMatched, Authentic, Inconclusive or NotAuthentic).</summary>
    public SignatureResult? SignatureResult { get; init; }
    /// <summary>The named signature authenticator who made that decision.</summary>
    public string? SignatureAuthenticator { get; init; }

    /// <summary>Quick opinion only: the written opinion, and the concerns behind "Concerns found".</summary>
    public QuickOpinionResult? QuickOpinion { get; init; }
    public List<string> QuickOpinionConcerns { get; init; } = [];

    /// <summary>The size on the label, for the report.</summary>
    public string? Size { get; init; }
    /// <summary>The competition the shirt was declared for (e.g. Premier League), for the report.</summary>
    public string? Competition { get; init; }

    /// <summary>
    /// Where the hologram label carrying the report reference goes on the shirt ("inside wash label"), for the report. Entered
    /// with the documents, and needed before the report and certificate can be issued.
    /// </summary>
    public string? HologramLocation { get; init; }

    /// <summary>The physical inspection as recorded, one row per check, printed on the evidence page.</summary>
    public List<InspectionCheck> Inspection { get; init; } = [];
}
