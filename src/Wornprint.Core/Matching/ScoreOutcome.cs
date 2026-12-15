using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <param name="Verdict">Match (the photo counts as a match), NotMatch (ruled out, or not this player/shirt) or Inconclusive.</param>
/// <param name="Score">
/// Not a score out of 100 (the spec forbids those): the number of different unique features that match in this photo.
/// </param>
/// <param name="Weights">Per finding: 1 when it counts towards the match, -1 when it contradicts, 0 otherwise.</param>
/// <param name="Contradicted">A clear contradiction was found: the photo is ruled out (spec section 4).</param>
/// <param name="MatchedFeatureIds">The unique features that match.</param>
public sealed record ScoreOutcome(MatchVerdict Verdict, int Score, IReadOnlyList<double> Weights, string Explanation,
    bool Contradicted = false, IReadOnlyList<int>? MatchedFeatureIds = null);
