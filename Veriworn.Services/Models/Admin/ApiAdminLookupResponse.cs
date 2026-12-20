using Veriworn.Core.Enum;
using Veriworn.Core.Models;

namespace Veriworn.Services.Models.Admin;

/// <summary>A dropdown value, with how many shirts and player shirt-size records use it, and the country of a club or competition.</summary>
public sealed record ApiAdminLookupResponse(int Id, LookupKind Kind, string Value, string? Color1, string? Color2, int SortOrder, int Used, bool IsCountry,
    int? CountryId, string? Country, int SizeRecords);
