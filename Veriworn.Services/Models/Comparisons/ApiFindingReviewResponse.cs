using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Comparisons;

/// <summary>
/// The photo's verdict and score after a detail's answer changed, and the detail's text, which follows the answer.
/// AiObservation: the AI's own text, when something else is shown in its place.
/// </summary>
public sealed record ApiFindingReviewResponse(MatchVerdict Verdict, int Score, string ScoringExplanation, string Observation, string? AiObservation);
