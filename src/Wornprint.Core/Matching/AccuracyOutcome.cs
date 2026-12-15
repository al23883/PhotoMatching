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
