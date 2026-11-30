using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Runs;

/// <summary>One feature checked on a match photo, with the feature details and both boxes (match photo and reference photo).</summary>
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
    bool Rejected = false);
