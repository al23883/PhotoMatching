namespace Veriworn.Services.Vision;

// ---- Stage 3: detailed comparison of one sighting against the fingerprint --------------------------

public sealed record CompareResult(
    string SightingConfirmed,
    string ReferenceSleeveLength,
    string ObservedSleeveLength,
    string AngleAndConditions,
    List<CompareFinding> Findings,
    List<AdditionalObservation> AdditionalObservations,
    string OverallAssessment,
    string Confidence,
    string? PoppyOnShirt = null,
    string? PoppyInPhoto = null);
