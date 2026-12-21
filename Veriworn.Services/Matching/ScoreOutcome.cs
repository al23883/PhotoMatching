using Veriworn.Core.Enum;

namespace Veriworn.Services.Matching;

/// <param name="Verdict">Match (the photo counts as a match), NotMatch (ruled out, or not this player/shirt) or Inconclusive.</param>
/// <param name="Score">
/// Not a score out of 100 (the spec forbids those): the number of different unique features that match in this photo,
/// with all alignment details together counting as one at most (<see cref="FeatureAreas.CountUnique"/>).
/// </param>
/// <param name="Weights">Per finding: 1 when it matches, -1 when it doesn't, 0 otherwise; half that for an alignment detail.</param>
/// <param name="Contradicted">A clear contradiction was found: the photo is ruled out (spec section 4).</param>
/// <param name="MatchedFeatureIds">Every unique feature that matches, alignment details included.</param>
public sealed record ScoreOutcome(MatchVerdict Verdict, int Score, IReadOnlyList<double> Weights, string Explanation,
    bool Contradicted = false, IReadOnlyList<int>? MatchedFeatureIds = null);
