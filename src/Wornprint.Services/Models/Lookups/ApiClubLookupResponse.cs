namespace Wornprint.Services.Models.Lookups;

/// <summary>A club or country (IsCountry) for the shirt form, with its kit colours.</summary>
public sealed record ApiClubLookupResponse(string Value, string? Color1, string? Color2, bool IsCountry);
