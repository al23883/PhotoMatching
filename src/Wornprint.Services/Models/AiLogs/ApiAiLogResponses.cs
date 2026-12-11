namespace Wornprint.Services.Models.AiLogs;

/// <summary>Which AI log rows to list. At least a shirt or a run is required; the rest narrow it down.</summary>
public sealed record ApiAiLogQuery(
    int? ShirtId = null, int? RunId = null, int? SourceImageId = null, int? SightingId = null, int? ComparisonId = null,
    string? Stage = null);

/// <summary>One AI round trip on the log list (no request or response bodies).</summary>
public sealed record ApiAiLogSummaryResponse(
    long Id,
    Guid CallId,
    int Turn,
    string Stage,
    string Model,
    string Kind,
    DateTime StartedUtc,
    int DurationMs,
    string? StopReason,
    long InputTokens,
    long CacheReadTokens,
    long CacheWriteTokens,
    long OutputTokens,
    decimal CostUsd,
    string? Error,
    int? ShirtId,
    int? RunId,
    int? SourceImageId,
    int? SightingId,
    int? ComparisonId);

/// <summary>A whole list: the rows (newest first, capped) and totals over every matching row.</summary>
public sealed record ApiAiLogListResponse(
    List<ApiAiLogSummaryResponse> Items,
    int Total,
    long InputTokens,
    long OutputTokens,
    decimal CostUsd,
    int Errors);

/// <summary>One AI round trip with the request as sent and the response as received (both JSON text).</summary>
public sealed record ApiAiLogDetailResponse(
    ApiAiLogSummaryResponse Summary,
    string? ItemId,
    string? BatchId,
    string? MessageId,
    string RequestJson,
    string? ResponseJson);
