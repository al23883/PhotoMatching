namespace Wornprint.Services.Models.Comparisons;

/// <summary>An examiner decision on one detail of a compared photo: true removes it from the evidence.</summary>
public sealed record ApiFindingReviewRequest(bool Rejected);
