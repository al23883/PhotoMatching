using Veriworn.Core.Enum;
using Veriworn.Core.Models;

namespace Veriworn.Services.Matching;

/// <param name="ByExaminer">The answer was set by the examiner on the results page, not read by the AI.</param>
/// <param name="SetByExaminer">The examiner chose this answer themselves (not a clear AI reading left ticked).</param>
/// <param name="Partial">The examiner said it only partly matches: seen, but counted neither for nor against the shirt.</param>
public sealed record ScoredFinding(ShirtFeature Feature, FindingResult Result, string Certainty, string Observation, bool ByExaminer = false,
    bool SetByExaminer = false, bool Partial = false)
{
    public FeatureArea Area => FeatureAreas.Of(Feature);
    public FeatureAnswer Answer => Partial ? FeatureAnswer.Partial : FeatureAreas.Answer(Result, Certainty);
}
