namespace Wornprint.Services.Models.AiLogs;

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
