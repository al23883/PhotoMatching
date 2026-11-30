namespace Wornprint.Services.Models.Shirts;

/// <summary>A shirt's details, for creating or updating it.</summary>
public sealed record ApiShirtRequest(string Title, string? Club, string? Season, string? KitType, string? Manufacturer,
    string? PlayerName, string? SquadNumber, string? NameOnBack, string? Notes, string[]? MatchOn = null, string? SleeveLength = null);
