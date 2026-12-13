namespace Wornprint.Core.Grading;

/// <summary>Every pre-check and examiner question has exactly these answers.</summary>
public enum YesNoCantTell { Yes, No, CantTell }

/// <summary>The seven pre-checks of spec section 2, in the spec's order. Any No stops the process for human review.</summary>
public enum PreCheck
{
    ClubOrCountry, SeasonAndKit, ManufacturerAndDesign, SleeveLength, NameAndNumber, CompetitionPatches, OneOffPrints,
}

/// <summary>What counts as documented provenance (spec section 1). A customer's word alone is not on this list.</summary>
public enum ProvenanceDocument
{
    Letter, SignedStatement, ClubOrKitStaffRecord, AuctionRecordWithHistory, PhotoOfPlayerWithShirt,
}

/// <summary>Wear seen on the shirt by the person inspecting it.</summary>
public enum WearEvidence { None, SignsOfWear, ClearMatchWear }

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

    /// <summary>Full authentication (graded report) or the quick opinion (written opinion only: no grade, no COA, no paid photos).</summary>
    public ReportService Service { get; init; } = ReportService.Full;

    /// <summary>The shirt carries a signature.</summary>
    public bool Signed { get; init; }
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
}

/// <summary>What the customer bought: full authentication, or the £20 quick opinion.</summary>
public enum ReportService { Full, QuickOpinion }

/// <summary>The quick opinion's only two answers.</summary>
public enum QuickOpinionResult { ConsistentWithPlayerSpec, ConcernsFound }

/// <summary>
/// The signature add-on (spec section 1): its own result, decided by a named signature authenticator, and never
/// part of the shirt grade.
/// </summary>
public static class SignatureCheck
{
    /// <summary>The results a signature authenticator can give.</summary>
    public static bool IsDecision(SignatureResult r) => r is SignatureResult.AuthenticPhotoMatched or SignatureResult.Authentic
        or SignatureResult.Inconclusive or SignatureResult.NotAuthentic;

    /// <summary>The signature result to report: No signature, Not checked (add-on not bought), or the authenticator's decision.</summary>
    public static SignatureResult Of(GradingAnswers a) =>
        !a.Signed ? SignatureResult.NoSignature
        : !a.SignatureAddOn ? SignatureResult.NotChecked
        : a.SignatureResult is { } r && IsDecision(r) ? r
        : SignatureResult.NotChecked;

    /// <summary>What still has to be answered before a report with this signature check can be issued.</summary>
    public static IReadOnlyList<string> Missing(GradingAnswers a)
    {
        if (!a.Signed || !a.SignatureAddOn) return [];
        var list = new List<string>();
        if (a.SignatureResult is not { } r || !IsDecision(r)) list.Add("Signature result");
        if (string.IsNullOrWhiteSpace(a.SignatureAuthenticator)) list.Add("Signature authenticator's name");
        return list;
    }

    /// <summary>A Not authentic signature means the shirt may never be described or listed as signed.</summary>
    public static bool MayBeDescribedAsSigned(GradingAnswers a) => a.Signed && Of(a) != SignatureResult.NotAuthentic;
}
