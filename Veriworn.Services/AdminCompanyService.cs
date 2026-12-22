using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;

namespace Veriworn.Services;

public sealed class AdminCompanyService(VeriwornDbContext db, UserManager<AppUser> users) : IAdminCompanyService
{
    public Task<List<ApiAdminCompanyResponse>> ListAsync() =>
        db.Companies.OrderBy(c => c.Name).Select(AdminMapper.ToAdminCompany(db)).ToListAsync();

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiAdminCreateCompanyRequest request)
    {
        var name = Text.Clean(request.Name);
        if (name is null) return ServiceError.BadRequest("Give the company a name.");
        var admin = await users.FindByEmailAsync(request.AdminEmail?.Trim() ?? "");
        if (admin is null) return ServiceError.BadRequest("Choose an existing user to be the Company Admin.");
        var c = await db.CreateCompanyAsync(name.Length > 200 ? name[..200] : name, admin.Id);
        return new ApiIdResponse(c.Id);
    }
}
