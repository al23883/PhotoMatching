using Veriworn.Services.Grading;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Models.Grading;

/// <summary>A shirt's grading answers, the games of the graded run under the photo-match rules, and the resulting grade.
/// PendingRunId: a newer search still being analysed, whose games the grade is waiting for.</summary>
public sealed record ApiGradingResponse(
    int ShirtId,
    GradingAnswers Answers,
    int? RunId,
    int? GradedRunId,
    bool PatternVaries,
    List<ApiGradingRunResponse> Runs,
    List<GameScore> Games,
    ApiGradeResultResponse Result,
    DateTime? UpdatedUtc,
    string? UpdatedBy,
    int? PendingRunId = null);
