using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Models.Libraries;

namespace Veriworn.Tests;

/// <summary>A linked folder is read from the server's own disk, where other companies' photos may be.</summary>
public class LinkedFolderTests
{
    [Theory]
    [InlineData(LibraryKind.Folder)]
    [InlineData(LibraryKind.GettyImages)]
    public async Task A_companys_owner_cannot_link_a_folder_on_the_server(LibraryKind kind)
    {
        using var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "bob", UserName = "bob" });
        db.Companies.Add(new Company { Id = 1, Name = "Other", Slug = "other", Members = [new() { UserId = "bob", Role = CompanyRole.CompanyAdmin }] });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("bob");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("other");

        // The same answer for a folder that exists and one that doesn't, so it can't be used to look around the server.
        var service = new LibraryService(db, null!, null!, user, company);
        foreach (var path in new[] { Path.GetTempPath(), @"C:\no\such\folder" })
        {
            var result = await service.CreateAsync(new ApiCreateLibraryRequest("Peek", kind, path), default);
            Assert.Equal(ServiceError.Forbidden(), result.Error);
        }
        Assert.Empty(db.Libraries);
    }
}
