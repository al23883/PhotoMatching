namespace Wornprint.Services.Models.AiLogs;

/// <summary>A whole list: the rows (newest first, capped) and totals over every matching row.</summary>
public sealed record ApiAiLogListResponse(
    List<ApiAiLogSummaryResponse> Items,
    int Total,
    long InputTokens,
    long OutputTokens,
    decimal CostUsd,
    int Errors);
