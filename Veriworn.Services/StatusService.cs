using Microsoft.Extensions.Options;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Status;
using Veriworn.Services.Vision;

namespace Veriworn.Services;

public sealed class StatusService(IOptions<ClaudeOptions> options, ICurrentUser currentUser, ICurrentCompany currentCompany, IClaudeKeys keys) : IStatusService
{
    public async Task<ApiStatusResponse> GetAsync()
    {
        if (currentCompany.Id is not int id) return new(options.Value.Model, true);
        var canManage = currentUser.IsSiteAdmin || CompanyMapper.CanManage(currentCompany.Role);
        return new(options.Value.Model, await keys.HasKeyAsync(id), id, canManage);
    }
}
