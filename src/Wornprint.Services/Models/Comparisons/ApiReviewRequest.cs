using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Comparisons;

/// <summary>An examiner decision on a compared photo.</summary>
public sealed record ApiReviewRequest(ReviewStatus Review, string? Note);
