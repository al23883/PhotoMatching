namespace Veriworn.Services.Investigations;

/// <summary>Where a lined-up feature should be on the match photo, worked out from the logo, crest and sponsor.</summary>
/// <param name="MatchCrop">The close-up sent to the AI: the spot with a margin, because the prediction is approximate.</param>
/// <param name="Spot">The spot itself, the same area as the feature's box on the reference photo. Null when too small to mark.</param>
internal sealed record AlignedSpot(InvestigationRunner.AlignedFeature Feature, int[] MatchCrop, int[]? Spot);
