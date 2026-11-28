using Microsoft.EntityFrameworkCore;
using Wornprint.Data;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Lookups;

namespace Wornprint.Services.Implementations;

public sealed class LookupService(WornprintDbContext db) : ILookupService
{
    public async Task<ApiLookupsResponse> GetAsync() =>
        (await db.Lookups.OrderBy(l => l.SortOrder).ThenBy(l => l.Value).ToListAsync()).ToResponse();
}
