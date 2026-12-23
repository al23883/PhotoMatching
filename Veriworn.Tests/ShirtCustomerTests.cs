using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Veriworn.API.Controllers;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Models.Shirts;

namespace Veriworn.Tests;

/// <summary>Who a shirt is being checked for: saved with the shirt, for its own company only.</summary>
public class ShirtCustomerTests
{
    private static readonly ApiShirtCustomer Jo = new(" Jo ", "Smith", "jo@example.com", "07700 900123", "1 High Street\nLeeds");

    private static async Task<(VeriwornDbContext Db, ShirtService Shirts)> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "ann", UserName = "ann" });
        db.Companies.AddRange(
            new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.User }] },
            new Company { Id = 2, Name = "Other", Slug = "other" });
        db.Shirts.AddRange(new Shirt { Id = 10, CompanyId = 1, Title = "Shirt", Club = "Leeds" }, new Shirt { Id = 20, CompanyId = 2, Title = "Theirs" });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");
        return (db, new ShirtService(db, null!, null!, user, company));
    }

    [Fact]
    public async Task It_is_saved_with_the_shirt()
    {
        var (db, shirts) = await SeedAsync();
        using var _ = db;
        Assert.True((await shirts.UpdateCustomerAsync(10, Jo)).Succeeded);
        var saved = (await shirts.GetAsync(10)).Value!;
        Assert.Equal(Jo with { FirstName = "Jo" }, saved.Customer);
        Assert.Equal("Leeds", saved.Club);
    }

    [Fact]
    public async Task A_gap_a_bad_email_or_another_companys_shirt_is_refused()
    {
        var (db, shirts) = await SeedAsync();
        using var _ = db;
        foreach (var bad in new[] { Jo with { FirstName = "" }, Jo with { Surname = null }, Jo with { Email = " " }, Jo with { Phone = "" }, Jo with { Address = "" },
            Jo with { Email = "not an email" } })
            Assert.False((await shirts.UpdateCustomerAsync(10, bad)).Succeeded);
        Assert.False((await shirts.UpdateCustomerAsync(20, Jo)).Succeeded);
        Assert.All(await db.Shirts.AsNoTracking().ToListAsync(), s => Assert.Null(s.CustomerFirstName));
    }

    [Fact]
    public void The_audit_log_does_not_keep_it() =>
        Assert.False(typeof(ShirtsController).GetMethod(nameof(ShirtsController.UpdateCustomer))!.GetCustomAttribute<AuditAttribute>()!.KeepRequest);
}
