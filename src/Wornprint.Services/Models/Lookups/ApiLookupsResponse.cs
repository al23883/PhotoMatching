namespace Wornprint.Services.Models.Lookups;

/// <summary>Dropdown values for the shirt form.</summary>
public sealed record ApiLookupsResponse(List<string> KitTypes, List<string> Manufacturers, List<ApiClubLookupResponse> ClubCountries, List<string> Competitions);
