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
    List<string> Steps);
