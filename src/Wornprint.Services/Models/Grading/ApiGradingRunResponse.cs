namespace Wornprint.Services.Models.Grading;

/// <summary>A completed run of the shirt that can be graded.</summary>
public sealed record ApiGradingRunResponse(int Id, DateTime CreatedUtc, string LibraryName);
