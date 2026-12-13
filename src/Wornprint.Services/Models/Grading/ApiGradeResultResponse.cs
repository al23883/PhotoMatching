namespace Wornprint.Services.Models.Grading;

/// <summary>
/// The calculated grade. Grade is "1".."10" or "10★", null when it can't be graded yet (see Missing and ReviewReasons).
/// Summary is the fixed sentence for the grade (spec section 6). Steps explain which rule gave the grade.
/// </summary>
public sealed record ApiGradeResultResponse(
    string? Grade,
    string? GradeName,
    bool? Passed,
    string PhotoMatch,
    string? MatchedGame,
    string Summary,
    bool NeedsReview,
    List<string> Missing,
    List<string> ReviewReasons,
    List<string> Caps,
    List<string> Steps,
    /// <summary>A newer results run is still going: the grade waits for it and will update when it finishes.</summary>
    bool ResultsPending = false,
    /// <summary>The latest grade this shirt has had: the current grade, or while it can't be graded (e.g. new results waiting for review) the last one given.</summary>
    string? LastGrade = null,
    string? LastGradeName = null,
    /// <summary>Every game the shirt is photo-matched to, the one that sets the grade first.</summary>
    List<ApiMatchedGameResponse>? MatchedGames = null);

/// <summary>A game the shirt is photo-matched to: its name, its match photos, and whether it sets the grade.</summary>
public sealed record ApiMatchedGameResponse(string Game, int Photos, bool SetsGrade);
