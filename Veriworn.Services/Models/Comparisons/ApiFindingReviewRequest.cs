using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Comparisons;

/// <summary>
/// An examiner decision on one detail of a compared photo. Rejected removes it from the evidence; Answer sets the
/// examiner's own reading (Match / Partial / NoMatch / CantSee), replacing the AI's; null puts the AI's answer back.
/// </summary>
public sealed record ApiFindingReviewRequest(bool Rejected, FeatureAnswer? Answer = null);
