using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Runs;

/// <summary>A run on the reports list.</summary>
public sealed record ApiRunSummaryResponse(
    int Id,
    int ShirtId,
    string ShirtTitle,
    int LibraryId,
    string LibraryName,
    int? ShirtCoverImageId,
    string ShirtDetails,
    RunStatus Status,
    string? StatusMessage,
    DateTime CreatedUtc,
    DateTime? FinishedUtc,
    int TotalImages,
    int CandidateCount,
    bool Economy,
    decimal CostUsd,
    int Matches,
    string? Model);
