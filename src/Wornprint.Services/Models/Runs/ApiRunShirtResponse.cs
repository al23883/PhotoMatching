namespace Wornprint.Services.Models.Runs;

public sealed record ApiRunShirtResponse(int Id, string Title, string? Club, string? Season, string? KitType, string? PlayerName,
    string? SquadNumber, string? NameOnBack, string? FingerprintSummary, string? Manufacturer = null, string? SleeveLength = null,
    bool IsCountry = false);
