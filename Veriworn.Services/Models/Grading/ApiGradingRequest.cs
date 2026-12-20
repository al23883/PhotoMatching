using Veriworn.Services.Grading;

namespace Veriworn.Services.Models.Grading;

/// <summary>
/// The examiner's grading answers for a shirt. RunId picks the run whose photos are graded (null: the latest completed
/// run). PatternVaries: whether the kit's pattern falls differently on every shirt, so pattern features count as unique.
/// </summary>
public sealed record ApiGradingRequest(GradingAnswers Answers, int? RunId = null, bool PatternVaries = true);
