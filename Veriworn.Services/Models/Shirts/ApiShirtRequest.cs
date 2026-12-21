namespace Veriworn.Services.Models.Shirts;

/// <summary>A shirt's details, for creating or updating it. IsCountry: a national team shirt (Club then names the country). Notes: what the AI should look for (required).</summary>
public sealed record ApiShirtRequest(string Title, string? Club, string? Season, string? KitType, string? Manufacturer,
    string? PlayerName, string? SquadNumber, string? NameOnBack, string? Notes, string? SleeveLength = null,
    bool IsCountry = false);
