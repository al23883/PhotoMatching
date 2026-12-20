using Microsoft.EntityFrameworkCore;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Lookups;

namespace Veriworn.Services;

public sealed class LookupService(VeriwornDbContext db) : ILookupService
{
    public async Task<ApiLookupsResponse> GetAsync() =>
        (await db.Lookups.OrderBy(l => l.SortOrder).ThenBy(l => l.Value).ToListAsync()).ToResponse();
}
