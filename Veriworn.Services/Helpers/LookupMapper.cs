using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Lookups;

namespace Veriworn.Services.Helpers;

public static class LookupMapper
{
    /// <summary>All dropdown values, grouped by kind for the shirt form.</summary>
    public static ApiLookupsResponse ToResponse(this IReadOnlyCollection<LookupValue> all) => new(
        all.Where(l => l.Kind == LookupKind.KitType).Select(l => l.Value).ToList(),
        all.Where(l => l.Kind == LookupKind.Manufacturer).Select(l => l.Value).ToList(),
        all.Where(l => l.Kind == LookupKind.ClubCountry).Select(l => new ApiClubLookupResponse(l.Value, l.Color1, l.Color2, l.IsCountry)).ToList(),
        all.Where(l => l.Kind == LookupKind.Competition).Select(l => l.Value).ToList());

    public static ApiAdminLookupResponse ToAdminResponse(this LookupValue l, int used, int sizeRecords) =>
        new(l.Id, l.Kind, l.Value, l.Color1, l.Color2, l.SortOrder, used, l.IsCountry, l.CountryId, l.Country?.Value, sizeRecords);
}
