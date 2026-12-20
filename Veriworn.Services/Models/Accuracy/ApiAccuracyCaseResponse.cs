using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Models.Accuracy;

/// <summary>A reviewed photo where the app's verdict (then or now) disagreed with the examiner.</summary>
public sealed record ApiAccuracyCaseResponse(
    int RunId, int ComparisonId, int ImageId, string Shirt, string Event,
    MatchVerdict Verdict, MatchVerdict TodaysVerdict, ReviewStatus Review,
    AccuracyOutcome Outcome, AccuracyOutcome TodaysOutcome, string? ReviewedBy, DateTime? ReviewedUtc);
