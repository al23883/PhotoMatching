using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Models.Runs;

/// <summary>Everything the run page and the printable report need, in one call.</summary>
public sealed record ApiRunDetailResponse(
    int Id,
    int CompanyId,
    RunStatus Status,
    string? StatusMessage,
    string? Error,
    DateTime CreatedUtc,
    DateTime? StartedUtc,
    DateTime? FinishedUtc,
    int TotalImages,
    int ScannedImages,
    int CandidateCount,
    int ComparedCount,
    long InputTokens,
    long OutputTokens,
    int ReusedScans,
    int ReusedComparisons,
    bool Economy,
    int PrescreenedOut,
    decimal CostUsd,
    int FailedScans,
    ApiRunShirtResponse Shirt,
    ApiShirtLandmarksResponse? ShirtLandmarks,
    ApiRunLibraryResponse Library,
    int FeatureCount,
    List<ApiRunReferenceImageResponse> ReferenceImages,
    ReportResult? Report,
    List<ApiComparisonResponse> Comparisons,
    List<GameScore> Games,
    List<ApiCandidateResponse> Candidates,
    decimal? CostCapUsd = null,
    bool CostCapReached = false,
    int SleeveExcluded = 0,
    string? Model = null,
    List<ApiNotComparedPhotoResponse>? NotCompared = null);
