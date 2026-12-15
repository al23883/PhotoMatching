using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <summary>
/// Grades verdicts against the photos examiners have confirmed or rejected. Those decisions are the closest thing
/// the app has to known answers, so they show how far its verdicts can be trusted, and whether a change to the
/// rules makes them better or worse.
/// </summary>
public static class Accuracy
{
    /// <summary>Null for a photo nobody has reviewed.</summary>
    public static AccuracyOutcome? Grade(MatchVerdict verdict, ReviewStatus review) => review switch
    {
        ReviewStatus.Confirmed => verdict switch
        {
            MatchVerdict.Match or MatchVerdict.ProbableMatch => AccuracyOutcome.Agreed,
            MatchVerdict.Inconclusive => AccuracyOutcome.Cautious,
            _ => AccuracyOutcome.MissedMatch,
        },
        ReviewStatus.Rejected => verdict switch
        {
            MatchVerdict.NotMatch => AccuracyOutcome.Agreed,
            MatchVerdict.Inconclusive => AccuracyOutcome.Cautious,
            _ => AccuracyOutcome.FalseMatch,
        },
        _ => null,
    };
}
