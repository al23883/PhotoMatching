using Microsoft.Extensions.Options;
using Wornprint.Core;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Status;

namespace Wornprint.Services.Implementations;

public sealed class StatusService(IOptions<ClaudeOptions> options, WornprintDbContext db, ICurrentUser currentUser, ClaudeKeys keys) : IStatusService
{
    public async Task<ApiStatusResponse> GetAsync()
    {
        var uid = currentUser.Id;
        if (uid is null) return new(options.Value.Model, true);
        var companyId = await db.CurrentCompanyIdAsync(uid);
        if (companyId is not int id) return new(options.Value.Model, true);
        var canManage = currentUser.IsSiteAdmin || CompanyMapper.CanManage(await db.RoleInAsync(uid, id));
        return new(options.Value.Model, await keys.HasKeyAsync(id), id, canManage);
    }
}
