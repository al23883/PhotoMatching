using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Grading;
using Veriworn.Services.Models.Grading;
using Veriworn.Services.Models.Reports;

namespace Veriworn.Tests;

/// <summary>Where the hologram goes is filled in with the documents, and nothing is issued without it.</summary>
public class HologramLocationTests
{
    private static readonly GradingAnswers Answers = ManualGradeTests.Answers();

    private static async Task<(VeriwornDbContext Db, GradingService Grading, ShirtReportService Reports)> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Users.Add(new AppUser { Id = "ann", UserName = "ann" });
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.User }] });
        db.Companies.Add(new Company { Id = 2, Name = "Other", Slug = "other" });
        db.Shirts.Add(new Shirt { Id = 10, CompanyId = 1, Title = "Leeds 1974" });
        db.Shirts.Add(new Shirt { Id = 20, CompanyId = 2, Title = "Another company's" });
        await db.SaveChangesAsync();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        await company.OpenAsync("iconic");
        var grading = new GradingService(db, user, company);
        await grading.SaveAsync(10, new ApiGradingRequest(Answers));
        return (db, grading, new ShirtReportService(db, grading, null!, null!, null!, user));
    }

    private static async Task<string?> IssueErrorAsync(ShirtReportService reports) =>
        (await reports.IssueAsync(10, new ApiIssueReportRequest(null, false, null, null))).Error?.Message;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Nothing_is_issued_until_it_is_filled_in(string? blank)
    {
        var (db, _, reports) = await SeedAsync();
        var r = (await reports.SetHologramAsync(10, new ApiHologramRequest(blank))).Value!;
        Assert.True(r.HologramMissing);
        Assert.Empty(r.Blockers);
        Assert.Contains("hologram", await IssueErrorAsync(reports));
        Assert.Empty(db.ShirtReports);

        r = (await reports.SetHologramAsync(10, new ApiHologramRequest(" inside wash label "))).Value!;
        Assert.Equal((false, "inside wash label"), (r.HologramMissing, r.HologramLocation));
        Assert.Equal("Fixed when issued, inside wash label", r.Draft.Summary.Single(x => x.Label == "Hologram label").Value);
        // Past the hologram: the next thing it asks for is the signature.
        Assert.Contains("signature", await IssueErrorAsync(reports));
    }

    [Fact]
    public async Task Saving_the_grading_never_changes_it()
    {
        var (_, grading, reports) = await SeedAsync();
        await reports.SetHologramAsync(10, new ApiHologramRequest("inside collar"));
        await grading.SaveAsync(10, new ApiGradingRequest(Answers with { Size = "L" }));
        await grading.SaveAsync(10, new ApiGradingRequest(Answers with { HologramLocation = "from an old page" }));
        Assert.Equal("inside collar", (await reports.GetAsync(10)).Value!.HologramLocation);
    }

    [Fact]
    public async Task Another_companys_shirt_is_not_found()
    {
        var (db, _, reports) = await SeedAsync();
        Assert.Null((await reports.SetHologramAsync(20, new ApiHologramRequest("hem"))).Value);
        Assert.False(await db.ShirtGradings.AnyAsync(g => g.ShirtId == 20));
    }

    [Fact]
    public void A_quick_opinion_has_no_hologram() =>
        Assert.False(ShirtReportService.HologramMissing(new GradingAnswers { Service = ReportService.QuickOpinion }));
}
