using Wornprint.Core.Domain;
using Wornprint.Core.Matching;

namespace Wornprint.Services.Models.Runs;

/// <summary>One feature checked on a match photo, with the feature details and both boxes (match photo and reference photo).
/// Observation is the examiner's wording when there is one; AiObservation is then the AI's own.</summary>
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
    string? AiObservation = null);
