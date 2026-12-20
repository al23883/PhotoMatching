using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Models.Runs;

/// <summary>One compared match photo, with its findings feature by feature.</summary>
public sealed record ApiComparisonResponse(
    int Id,
    MatchVerdict Verdict,
    int Score,
    string ModelConfidence,
    string AngleAndConditions,
    string Assessment,
    string ScoringExplanation,
    ReviewStatus Review,
    string? ReviewNote,
    List<AdditionalObservation> AdditionalObservations,
    ApiComparisonImageResponse Image,
    ApiComparisonSightingResponse Sighting,
    List<ApiLandmarkRegionResponse>? LandmarkRegions,
    List<ApiFindingResponse> Findings,
    string? ReviewedBy = null,
    DateTime? ReviewedUtc = null);
