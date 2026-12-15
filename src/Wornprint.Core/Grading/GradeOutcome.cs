using Wornprint.Core.Matching;

namespace Wornprint.Core.Grading;

/// <summary>
/// The result of grading. <see cref="Grade"/> is null when the shirt can't be graded yet: answers are missing, or the
/// rules don't decide it (genuineness undecided) and it waits for human review.
/// </summary>
public sealed record GradeOutcome(
    Grade? Grade,
    PhotoMatchResult PhotoMatch,
    GameScore? MatchedGame,
    IReadOnlyList<string> Missing,
    IReadOnlyList<string> ReviewReasons,
    IReadOnlyList<string> Caps,
    IReadOnlyList<string> Steps,
    /// <summary>For grade 3: what didn't fit ("season", "game", "player").</summary>
    IReadOnlyList<string> DoesNotFit,
    /// <summary>Other games the shirt is photo-matched to as well (a shirt can be worn in more than one game).</summary>
    IReadOnlyList<GameScore>? AlsoMatched = null)
{
    public bool? Passed => Grade is { } g ? Grades.Passed(g) : null;
    public bool NeedsReview => ReviewReasons.Count > 0;
}
