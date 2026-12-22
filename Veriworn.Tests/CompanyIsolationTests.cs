using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;

namespace Veriworn.Tests;

/// <summary>The company in the address decides what can be seen, whoever is asking.</summary>
public class CompanyIsolationTests
{
    // Ann is in both companies, Bob only in the second.
    private static async Task<VeriwornDbContext> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.AddRange(new AppUser { Id = "ann", UserName = "ann" }, new AppUser { Id = "bob", UserName = "bob" });
        db.Companies.AddRange(
            new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.CompanyAdmin }] },
            new Company { Id = 2, Name = "Other", Slug = "other", Members = [new() { UserId = "ann", Role = CompanyRole.User }, new() { UserId = "bob", Role = CompanyRole.CompanyAdmin }] });
        db.Shirts.AddRange(new Shirt { Id = 10, CompanyId = 1, Title = "Iconic shirt" }, new Shirt { Id = 20, CompanyId = 2, Title = "Other shirt" });
        await db.SaveChangesAsync();
        return db;
    }

    [Theory]
    [InlineData("ann", "iconic", true)]
    [InlineData("ann", "other", true)]
    [InlineData("bob", "other", true)]
    [InlineData("bob", "iconic", false)]     // not a member
    [InlineData("bob", "no-such-co", false)]
    [InlineData("bob", null, false)]
    [InlineData(null, "iconic", false)]      // not signed in
    public async Task A_company_opens_only_for_its_members(string? user, string? slug, bool opens)
    {
        using var db = await SeedAsync();
        var company = new CurrentCompany(db, new FakeCurrentUser(user));
        Assert.Equal(opens, await company.OpenAsync(slug));
        Assert.Equal(opens, company.Id is not null);
    }

    [Fact]
    public async Task A_site_admin_opens_every_company_and_what_is_in_it()
    {
        using var db = await SeedAsync();
        var user = new FakeCurrentUser("bob", siteAdmin: true);
        var company = new CurrentCompany(db, user);
        Assert.True(await company.OpenAsync("iconic"));
        Assert.Equal(CompanyRole.CompanyAdmin, company.Role);
        Assert.NotNull(await new GradingService(db, user, company).MyShirtAsync(10));
        Assert.Null(await new GradingService(db, user, company).MyShirtAsync(20)); // the address still decides which company
        Assert.False(await company.OpenAsync("no-such-co"));
    }

    [Fact]
    public async Task A_company_that_is_refused_leaves_nothing_open()
    {
        using var db = await SeedAsync();
        var company = new CurrentCompany(db, new FakeCurrentUser("bob"));
        Assert.True(await company.OpenAsync("other"));
        Assert.False(await company.OpenAsync("iconic"));
        Assert.Null(company.Id);
        Assert.Null(company.Role);
    }

    [Fact]
    public async Task Another_companys_shirt_is_not_found_even_for_someone_in_both()
    {
        using var db = await SeedAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");
        var grading = new GradingService(db, user, company);
        Assert.NotNull(await grading.MyShirtAsync(10));
        Assert.Null(await grading.MyShirtAsync(20));
        await company.OpenAsync("other");
        Assert.Null(await grading.MyShirtAsync(10));
        Assert.NotNull(await grading.MyShirtAsync(20));
    }

    [Fact]
    public async Task With_no_company_in_the_address_nothing_is_found()
    {
        using var db = await SeedAsync();
        var user = new FakeCurrentUser("ann");
        var grading = new GradingService(db, user, new CurrentCompany(db, user));
        Assert.Null(await grading.MyShirtAsync(10));
        Assert.Null(await grading.MyShirtAsync(20));
    }

    [Fact]
    public async Task New_companies_with_the_same_name_get_different_addresses()
    {
        using var db = await SeedAsync();
        Assert.Equal("iconic-2", (await db.CreateCompanyAsync("Iconic", "bob")).Slug);
        Assert.Equal("iconic-3", (await db.CreateCompanyAsync("ICONIC!", "bob")).Slug);
    }
}
