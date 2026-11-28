using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Runs;

/// <summary>A candidate sighting, compared or still pending, so the run page can show progress live.</summary>
public sealed record ApiCandidateResponse(
    int SightingId,
    ApiCandidateImageResponse Image,
    string PositionInFrame,
    string ViewAngle,
    string? SquadNumber,
    string? NameOnBack,
    bool Compared,
    MatchVerdict? Verdict,
    int? Score,
    int? ComparisonId);
