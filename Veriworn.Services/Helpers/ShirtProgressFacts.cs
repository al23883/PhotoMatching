using Veriworn.Core.Enum;
using Veriworn.Services.Grading;

namespace Veriworn.Services.Helpers;

/// <summary>What <see cref="ShirtProgressRules"/> decides from. LatestRun: the shirt's newest search, null when there is none.</summary>
/// <param name="GameSettled">A photo of the newest search is confirmed as a match, or the examiner went on without a photo match.</param>
public sealed record ShirtProgressFacts(
    bool DetailsComplete, bool HasPhotos, RunStatus? LatestRun, bool GameSettled, GradingAnswers Answers, bool HasGrade, bool Issued);
