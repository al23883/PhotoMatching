using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Admin;

/// <summary>A dropdown value. IsCountry only applies to <see cref="LookupKind.ClubCountry"/> (a national team rather than a club).</summary>
public sealed record ApiLookupItemRequest(LookupKind Kind, string Value, string? Color1, string? Color2, bool IsCountry = false);
