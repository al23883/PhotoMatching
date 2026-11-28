using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Implementations;

public sealed class AdminCompanyService(WornprintDbContext db, UserManager<AppUser> users) : IAdminCompanyService
{
    public Task<List<ApiAdminCompanyResponse>> ListAsync() =>
        db.Companies.OrderBy(c => c.Name).Select(AdminMapper.ToAdminCompany(db)).ToListAsync();

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiAdminCreateCompanyRequest request)
    {
        var name = Text.Clean(request.Name);
        if (name is null) return ServiceError.BadRequest("Give the company a name.");
        var owner = await users.FindByEmailAsync(request.OwnerEmail?.Trim() ?? "");
        if (owner is null) return ServiceError.BadRequest("Choose an existing user to own the company.");
        var c = new Company { Name = name.Length > 200 ? name[..200] : name };
        c.Members.Add(new CompanyMember { UserId = owner.Id, Role = CompanyRole.Owner });
        db.Companies.Add(c);
        await db.SaveChangesAsync();
        return new ApiIdResponse(c.Id);
    }
}
