namespace Wornprint.Services.Models.AiLogs;

/// <summary>One AI round trip with the request as sent and the response as received (both JSON text).</summary>
public sealed record ApiAiLogDetailResponse(
    ApiAiLogSummaryResponse Summary,
    string? ItemId,
    string? BatchId,
    string? MessageId,
    string RequestJson,
    string? ResponseJson);
