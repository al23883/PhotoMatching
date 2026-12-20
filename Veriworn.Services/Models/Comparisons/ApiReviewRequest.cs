using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Comparisons;

/// <summary>An examiner decision on a compared photo.</summary>
public sealed record ApiReviewRequest(ReviewStatus Review, string? Note);
