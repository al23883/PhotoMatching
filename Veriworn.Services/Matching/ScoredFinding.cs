using Veriworn.Core.Enum;
using Veriworn.Core.Models;

namespace Veriworn.Services.Matching;

/// <param name="ByExaminer">The answer was set by the examiner on the results page, not read by the AI.</param>
/// <param name="SetByExaminer">The examiner chose this answer themselves (not a clear AI reading left ticked).</param>
public sealed record ScoredFinding(ShirtFeature Feature, FindingResult Result, string Certainty, string Observation, bool ByExaminer = false,
    bool SetByExaminer = false)
{
    public FeatureArea Area => FeatureAreas.Of(Feature);
    public FeatureAnswer Answer => FeatureAreas.Answer(Result, Certainty);
}
