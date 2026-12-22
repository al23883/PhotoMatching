using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Auditing;
using Veriworn.Services.Models.Audit;

namespace Veriworn.Tests;

public class AuditLogTests
{
    private readonly ServiceProvider services;
    private readonly DbAuditLog log;

    public AuditLogTests()
    {
        var name = Guid.NewGuid().ToString();
        services = new ServiceCollection().AddDbContext<VeriwornDbContext>(o => o.UseInMemoryDatabase(name)).BuildServiceProvider();
        log = new DbAuditLog(services.GetRequiredService<IServiceScopeFactory>(), NullLogger<DbAuditLog>.Instance);
        using var db = Db();
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic" });
        db.Users.Add(new AppUser { Id = "bob", UserName = "bob@example.test", Email = "bob@example.test", DisplayName = "Bob" });
        db.SaveChanges();
    }

    private VeriwornDbContext Db() => services.CreateScope().ServiceProvider.GetRequiredService<VeriwornDbContext>();
    private List<AuditEvent> Rows() => [.. Db().AuditEvents.OrderBy(a => a.Id)];
    private static AuditEntry Entry(string action, string? outcome = null, int shirt = 10) =>
        new(AuditArea.Grading, action) { UserId = "bob", CompanyId = 1, ShirtId = shirt, Outcome = outcome };

    [Fact]
    public async Task An_entry_says_who_for_which_company_and_when()
    {
        await log.WriteAsync(Entry("Shirt graded", "Grade 9"));
        var a = Assert.Single(Rows());
        Assert.Equal(("Bob", "bob@example.test", "Iconic", 10, "Grade 9"), (a.UserName, a.UserEmail, a.CompanyName, a.ShirtId, a.Outcome));
        Assert.InRange(a.CreatedUtc, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow);
    }

    [Fact]
    public async Task Signing_in_is_put_under_the_persons_company_when_they_have_only_one()
    {
        var signIn = new AuditEntry(AuditArea.SignIn, "Signed in") { UserId = "bob" };
        using (var db = Db()) { db.CompanyMembers.Add(new CompanyMember { CompanyId = 1, UserId = "bob" }); db.SaveChanges(); }
        await log.WriteAsync(signIn);
        using (var db = Db())
        {
            db.Companies.Add(new Company { Id = 2, Name = "Other", Slug = "other" });
            db.CompanyMembers.Add(new CompanyMember { CompanyId = 2, UserId = "bob" });
            db.SaveChanges();
        }
        await log.WriteAsync(signIn);
        Assert.Equal(["Iconic", null], Rows().Select(a => a.CompanyName));
    }

    [Fact]
    public async Task Saving_again_and_again_is_one_entry_but_the_order_of_things_is_kept()
    {
        await log.WriteAsync(Entry("Grading answers saved"));
        await log.WriteAsync(Entry("Grading answers saved"));
        await log.WriteAsync(Entry("Report issued"));
        await log.WriteAsync(Entry("Grading answers saved"));
        await log.WriteAsync(Entry("Grading answers saved", shirt: 11));
        Assert.Equal([("Grading answers saved", 2), ("Report issued", 1), ("Grading answers saved", 1), ("Grading answers saved", 1)],
            Rows().Select(a => (a.Action, a.Count)));
    }

    [Fact]
    public async Task The_same_thing_from_another_address_is_a_new_entry()
    {
        await log.WriteAsync(Entry("Signed in") with { IpAddress = "10.0.0.1" });
        await log.WriteAsync(Entry("Signed in") with { IpAddress = "10.0.0.1" });
        await log.WriteAsync(Entry("Signed in") with { IpAddress = "10.0.0.2" });
        Assert.Equal([("10.0.0.1", 2), ("10.0.0.2", 1)], Rows().Select(a => (a.IpAddress, a.Count)));
        Assert.Equal("10.0.0.2", Assert.Single((await new AdminAuditService(Db()).ListAsync(new() { Search = "0.0.2" })).Items).IpAddress);
    }

    [Fact]
    public async Task Page_views_can_be_hidden_to_show_only_what_was_done()
    {
        await log.WriteAsync(Entry("Shirt graded", "Grade 9"));
        await log.WriteAsync(new AuditEntry(AuditArea.PageViews, AuditActions.PageViewed) { UserId = "bob", Outcome = "Shirts (/iconic/shirts)" });
        var page = new AdminAuditService(Db());
        Assert.Equal(2, (await page.ListAsync(new())).Total);
        Assert.Equal("Shirt graded", Assert.Single((await page.ListAsync(new() { HidePageViews = true })).Items).Action);
        Assert.Equal(AuditActions.PageViewed, Assert.Single((await page.ListAsync(new() { HidePageViews = true, Area = AuditArea.PageViews })).Items).Action);
    }

    [Fact]
    public async Task The_same_thing_later_on_is_a_new_entry()
    {
        await log.WriteAsync(Entry("Signed in"));
        using (var db = Db()) { db.AuditEvents.Single().LastUtc -= DbAuditLog.RepeatWindow; db.SaveChanges(); }
        await log.WriteAsync(Entry("Signed in"));
        Assert.Equal(2, Rows().Count);
    }

    [Fact]
    public async Task A_grade_is_logged_only_when_it_changes()
    {
        foreach (var grade in new[] { "Grade 8", "Grade 8", "Grade 9", "Grade 8" })
        {
            await log.WriteAsync(Entry("Grading answers saved"));
            await log.WriteAsync(Entry(AuditActions.ShirtGraded, grade) with { OnlyIfOutcomeChanged = true });
        }
        Assert.Equal(["Grade 8", "Grade 9", "Grade 8"], Rows().Where(a => a.Action == AuditActions.ShirtGraded).Select(a => a.Outcome));
    }

    [Fact]
    public async Task A_log_that_cannot_be_written_never_fails_what_was_done()
    {
        var broken = new ServiceCollection().BuildServiceProvider();   // no database at all
        await new DbAuditLog(broken.GetRequiredService<IServiceScopeFactory>(), NullLogger<DbAuditLog>.Instance).WriteAsync(Entry("Signed in"));
    }

    [Fact]
    public void The_log_is_linked_to_nothing_so_deleting_a_shirt_or_account_cannot_remove_it()
    {
        var entity = Db().Model.FindEntityType(typeof(AuditEvent))!;
        Assert.Empty(entity.GetForeignKeys());
        Assert.Empty(entity.GetReferencingForeignKeys());
    }

    [Fact]
    public async Task The_page_filters_and_keeps_developer_information_for_the_details()
    {
        await log.WriteAsync(Entry("Shirt graded", "Grade 9") with { DeveloperInformation = "{}" });
        await log.WriteAsync(new AuditEntry(AuditArea.SignIn, "Signed in") { UserEmail = "who@example.test", Succeeded = false });
        var page = new AdminAuditService(Db());
        async Task<string[]> Find(ApiAuditQuery q) => [.. (await page.ListAsync(q)).Items.Select(a => a.Action)];

        Assert.Equal(["Signed in", "Shirt graded"], await Find(new() { Descending = true }));
        Assert.Equal(["Shirt graded"], await Find(new() { CompanyId = 1 }));
        Assert.Equal(["Shirt graded"], await Find(new() { Area = AuditArea.Grading }));
        Assert.Equal(["Signed in"], await Find(new() { FailedOnly = true }));
        Assert.Empty(await Find(new() { To = DateTime.UtcNow.AddDays(-1) }));
        Assert.Equal(2, (await Find(new() { From = DateTime.UtcNow.AddDays(-1) })).Length);
        var first = (await page.ListAsync(new() { CompanyId = 1 })).Items.Single();
        Assert.Equal(DateTimeKind.Utc, first.CreatedUtc.Kind);
        Assert.Equal("{}", (await page.GetAsync(first.Id)).Value!.DeveloperInformation);
    }
}
