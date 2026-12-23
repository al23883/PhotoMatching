using Veriworn.Core.Enum;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Grading;

/// <summary>
/// The result of grading. <see cref="Grade"/> is null when the shirt isn't graded: answers are missing, the rules don't
/// decide it (genuineness undecided) and it waits for human review, it <see cref="Failed"/> (a failed shirt gets no
/// grade, no report and no certificate), or it was a signature-only check (see <see cref="SignaturePassed"/>).
/// </summary>
public sealed record GradeOutcome(
    Grade? Grade,
    PhotoMatchResult PhotoMatch,
    GameScore? MatchedGame,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> ReviewReasons,
    IReadOnlyList<string> Caps,
    IReadOnlyList<string> Steps,
    /// <summary>For a fail: what didn't fit ("season", "game", "player").</summary>
    IReadOnlyList<string> DoesNotFit,
    /// <summary>Other games the shirt is photo-matched to as well (a shirt can be worn in more than one game).</summary>
    IReadOnlyList<GameScore>? AlsoMatched = null,
    /// <summary>The shirt (or, for a signature-only check, its signature) failed authentication: no grade is given.</summary>
    bool Failed = false,
    /// <summary>Signature-only check: true when the signature passed (graded AUTHENTIC), false when it failed.</summary>
    bool? SignaturePassed = null,
    /// <summary>The examiner sets the grade by hand, with no photo match (see <see cref="GradingAnswers.Manual"/>).</summary>
    bool Manual = false)
{
    /// <summary>True for a graded shirt or a passing signature-only check, false for a fail, null while undecided.</summary>
    public bool? Passed => Failed ? false : Grade is not null ? true : SignaturePassed;
    public bool NeedsReview => ReviewReasons.Count > 0;
}
