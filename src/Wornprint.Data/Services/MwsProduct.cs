namespace Wornprint.Data.Services;

/// <summary>The shirt-size facts read from one product page on the site.</summary>
public sealed record MwsProduct(string ProductId, string Url, string Type, string Player, string Size, string? Team, string? TeamCountry,
    string? Competition, string? Stage, string? Season, string? Game, DateOnly? Date);
