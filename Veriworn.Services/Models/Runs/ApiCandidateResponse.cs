using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Runs;

/// <summary>A candidate sighting, compared or still pending, so the run page can show progress live.
/// RuledOut: the quick pre-screen set it aside, so it is finished with and never gets a comparison.</summary>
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
    int? ComparisonId,
    bool RuledOut = false);
