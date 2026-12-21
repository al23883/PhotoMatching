using Veriworn.Core.Enum;

namespace Veriworn.Services.Matching;

/// <summary>One checked photo from a game, as input to <see cref="GameScorer"/>.</summary>
/// <param name="PictureHash">The photo's picture fingerprint (see ImageLoader.PictureHash), to spot burst shots.</param>
/// <param name="MarksMissingOnShirt">Marks (mud, stains, blood) seen in the photo that the shirt doesn't have.</param>
/// <param name="PoppyMismatch">Only one of the two shirts has a Remembrance poppy (see <see cref="Poppies"/>).</param>
public sealed record GamePhoto(int ComparisonId, ReviewStatus Review, IReadOnlyList<ScoredFinding> Findings, long? PictureHash = null,
    bool SightingConfirmed = true, bool SleeveMismatch = false, int MarksMissingOnShirt = 0, bool PoppyMismatch = false);
