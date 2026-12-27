using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Runs;

/// <summary>One feature checked on a match photo, with the feature details and both boxes (match photo and reference photo).
/// Observation always agrees with the answer (see FindingWording); AiObservation is the AI's own text when that isn't what is shown.
/// Alignment: it only shows where a badge or print sits, so it counts for less (see FeatureAreas.IsAlignment).
/// Mark: the same for details that record one mark (see SameMarks); each photo lists that mark once.</summary>
public sealed record ApiFindingResponse(
    int? ShirtFeatureId,
    FindingResult Result,
    string Certainty,
    string Observation,
    double Weight,
    FeatureCategory? Category,
    Permanence? Permanence,
    int? Distinctiveness,
    string? FeatureDescription,
    string? FeatureRegion,
    int[]? MatchBox,
    int? RefImageId,
    int[]? RefBox,
    bool Rejected = false,
    FeatureArea? Area = null,
    FeatureAnswer Answer = FeatureAnswer.CantSee,
    FeatureAnswer? ExaminerAnswer = null,
    string? AiObservation = null,
    bool Alignment = false,
    int? Mark = null);
