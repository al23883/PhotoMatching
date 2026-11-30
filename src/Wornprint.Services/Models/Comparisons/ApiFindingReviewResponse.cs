using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Comparisons;

/// <summary>The photo's verdict and score after a detail was removed or restored.</summary>
public sealed record ApiFindingReviewResponse(MatchVerdict Verdict, int Score, string ScoringExplanation);
