using Veriworn.Core.Enum;

namespace Veriworn.Services.Vision;

public sealed record ReportEvent(
    string EventLabel, string Confidence, string Reasoning, List<int> SupportingImageIds, List<int> ConflictingImageIds,
    List<ReportPoint>? KeyPoints = null, string? Game = null, MatchVerdict? Verdict = null, int? Score = null);
