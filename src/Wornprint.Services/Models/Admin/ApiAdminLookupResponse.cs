using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Admin;

/// <summary>A dropdown value, with how many shirts use it.</summary>
public sealed record ApiAdminLookupResponse(int Id, LookupKind Kind, string Value, string? Color1, string? Color2, int SortOrder, int Used, bool IsCountry);
