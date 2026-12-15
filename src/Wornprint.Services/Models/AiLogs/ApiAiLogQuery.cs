namespace Wornprint.Services.Models.AiLogs;

/// <summary>Which AI log rows to list. At least a shirt or a run is required; the rest narrow it down.</summary>
public sealed record ApiAiLogQuery(
    int? ShirtId = null, int? RunId = null, int? SourceImageId = null, int? SightingId = null, int? ComparisonId = null,
    string? Stage = null);
