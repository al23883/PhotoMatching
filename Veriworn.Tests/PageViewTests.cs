using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Auditing;
using Veriworn.Services.Models.Audit;

namespace Veriworn.Tests;

public class PageViewTests
{
    private readonly VeriwornDbContext db = new(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly AuditNotes notes = new();
    private CurrentCompany company = null!;

    public PageViewTests()
    {
        db.Companies.AddRange(new Company { Id = 1, Name = "Iconic", Slug = "iconic" }, new Company { Id = 2, Name = "Other", Slug = "other" });
        db.CompanyMembers.Add(new CompanyMember { CompanyId = 1, UserId = "bob" });
        db.Shirts.AddRange(new Shirt { Id = 10, CompanyId = 1, Title = "Saka 2025" }, new Shirt { Id = 20, CompanyId = 2, Title = "Theirs" });
        db.SaveChanges();
    }

    private async Task Open(string? path, string? page = "Shirt")
    {
        company = new CurrentCompany(db, new FakeCurrentUser("bob"));
        await new PageViewService(company, new AuditSubjects(db, company), notes).RecordAsync(new ApiPageViewRequest(path, page));
    }

    [Fact]
    public async Task A_page_is_recorded_with_its_company_and_shirt_but_not_what_follows_the_question_mark()
    {
        await Open("/iconic/shirts/10/overview?token=secret#top");
        Assert.Equal((AuditArea.PageViews, "Page viewed", "Shirt (/iconic/shirts/10/overview)", "Saka 2025", 10, 1),
            (notes.Area, notes.Action, notes.Outcome, notes.Subject?.Name, notes.Subject?.ShirtId, company.Id));
    }

    [Theory]
    [InlineData("/other/shirts/20/overview")]   // a company they aren't in
    [InlineData("/iconic/shirts/20/overview")]  // another company's shirt
    public async Task Nothing_of_another_companys_is_named(string path)
    {
        await Open(path);
        Assert.Null(notes.Subject);
        Assert.NotEqual(2, company.Id);
    }

    [Fact]
    public async Task A_page_outside_a_company_has_none()
    {
        await Open("/profile", "My Profile");
        Assert.Equal(("My Profile (/profile)", null), (notes.Outcome, company.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://example.test/")]
    public async Task Something_that_is_not_a_page_is_refused(string? path)
    {
        await Open(path);
        Assert.Null(notes.Action);
    }
}
