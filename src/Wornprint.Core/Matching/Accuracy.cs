using Wornprint.Core.Domain;

namespace Wornprint.Core.Matching;

/// <summary>How the app's verdict on a photo compares with the examiner's own decision.</summary>
public enum AccuracyOutcome
{
    /// <summary>The verdict and the examiner agree (a match the examiner confirmed, a non-match they rejected).</summary>
    Agreed,
    /// <summary>The app said Inconclusive: not wrong, but it couldn't decide what the examiner could.</summary>
    Cautious,
    /// <summary>The app called a confirmed photo "Not a match" (a missed match).</summary>
    MissedMatch,
    /// <summary>The app called a rejected photo a Match or Probable match (a false match: the costly kind).</summary>
    FalseMatch,
}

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
