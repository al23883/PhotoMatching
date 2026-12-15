namespace Wornprint.Services.Models.Data;

/// <summary>A shirt-size record joined to its player, team, competition and source.</summary>
public sealed record ApiShirtSizeResponse(int SizeId, int PlayerId, string Player, string Size, int? TeamId, string? Team, string? TeamCountry,
    int? CompetitionId, string? Competition, string? Stage, string? Season, string? Game, DateOnly? Date, int SourceId, string Source,
    string? SourceUrl, DateTime UpdatedUtc);
