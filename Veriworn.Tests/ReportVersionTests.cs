using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;

namespace Veriworn.Tests;

/// <summary>Opening an old version of an issued report: exactly what was issued then, never today's.</summary>
public class ReportVersionTests
{
    private static string Snapshot(string headline) =>
        $$"""{"title":"","headline":"{{headline}}","keyEvidence":[],"summary":[],"evidence":[],"games":[],"notes":[],"differences":[]}""";

    /// <param name="open">The company in the address, for someone who belongs to both.</param>
    private static async Task<ShirtReportService> SeedAsync(string open = "iconic")
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic", Members = [new() { UserId = "ann", Role = CompanyRole.User }] });
        db.Companies.Add(new Company { Id = 2, Name = "Other", Slug = "other", Members = [new() { UserId = "ann", Role = CompanyRole.User }] });
        db.Shirts.Add(new Shirt { Id = 10, CompanyId = 1, Title = "Leeds 1974" });
        db.Shirts.Add(new Shirt { Id = 11, CompanyId = 1, Title = "Never issued" });
        db.ShirtReports.Add(new ShirtReport { Id = 1, ShirtId = 10, CompanyId = 1, Reference = "TM-000001", Issue = 2, SnapshotJson = Snapshot("Grade 9"), SignatureFileId = 5, Issues =
        [
            new() { Issue = 1, SnapshotJson = Snapshot("Grade 8") },
            new() { Issue = 2, SnapshotJson = Snapshot("Grade 9"), SignatureFileId = 5 },
        ] });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        var user = new FakeCurrentUser("ann");
        var company = new CurrentCompany(db, user);
        Assert.True(await company.OpenAsync(open));
        return new ShirtReportService(db, new GradingService(db, user, company), null!, null!, null!, null!);
    }

    [Theory]
    [InlineData(null, 2, "Grade 9", true)]    // the public page: always the latest
    [InlineData(2, 2, "Grade 9", true)]
    [InlineData(1, 1, "Grade 8", false)]      // its signature picture wasn't kept, and the latest one is never shown for it
    public async Task A_version_opens_as_it_was_issued(int? version, int issue, string headline, bool signature)
    {
        var v = (await (await SeedAsync()).VerifyAsync("TM-000001", version)).Value!;
        Assert.Equal((issue, headline, signature), (v.Issue, v.Report.Headline, v.HasSignature));
        Assert.Equal(2, v.History.Count);
    }

    [Fact]
    public async Task The_shirts_own_company_can_open_a_replaced_version()
    {
        var v = (await (await SeedAsync()).GetVersionAsync(10, 1)).Value!;
        Assert.Equal((1, "Grade 8"), (v.Issue, v.Report.Headline));
    }

    [Theory]
    [InlineData("other", 10, 1)]   // another company's shirt, even for someone in both
    [InlineData("iconic", 10, 3)]  // no such version
    [InlineData("iconic", 11, 1)]  // never issued
    public async Task Other_versions_are_not_found(string open, int shirtId, int version)
    {
        var reports = await SeedAsync(open);
        Assert.NotNull((await reports.GetVersionAsync(shirtId, version)).Error);
        Assert.NotNull((await reports.GetVersionPhotoAsync(shirtId, version, 0, "hero")).Error);
        if (open == "other") Assert.NotNull((await reports.GetVersionSignatureAsync(shirtId, version)).Error);
    }

    [Theory]
    [InlineData("TM-000001", 3)]
    [InlineData("TM-000001", 0)]
    [InlineData("TM-999999", 1)]
    public async Task A_version_that_was_never_issued_is_not_found(string reference, int version) =>
        Assert.NotNull((await (await SeedAsync()).VerifyAsync(reference, version)).Error);
}
