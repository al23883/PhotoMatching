using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;

namespace Veriworn.Services;

public sealed class AdminOverviewService(VeriwornDbContext db, UserManager<AppUser> users) : IAdminOverviewService
{
    public async Task<ApiAdminOverviewResponse> GetAsync()
    {
        var runsByStatus = await db.Runs.GroupBy(r => r.Status).Select(x => new { Status = x.Key, Count = x.Count() }).ToListAsync();
        var lookupsByKind = await db.Lookups.GroupBy(l => l.Kind).Select(x => new { Kind = x.Key, Count = x.Count() }).ToListAsync();
        return new ApiAdminOverviewResponse(
            await users.Users.CountAsync(),
            await db.Companies.CountAsync(),
            (await users.GetUsersInRoleAsync(Roles.Admin)).Count,
            await db.Shirts.CountAsync(),
            await db.ShirtImages.CountAsync(),
            await db.Libraries.CountAsync(),
            await db.SourceImages.CountAsync(s => !s.Missing),
            runsByStatus.Sum(x => x.Count),
            runsByStatus.ToDictionary(x => x.Status.ToString(), x => x.Count),
            await db.Runs.SumAsync(r => (long?)r.InputTokens) ?? 0,
            await db.Runs.SumAsync(r => (long?)r.OutputTokens) ?? 0,
            lookupsByKind.ToDictionary(x => x.Kind.ToString(), x => x.Count),
            await db.ReportAuditLogs.Select(l => l.Reference).Distinct().CountAsync());
    }
}
