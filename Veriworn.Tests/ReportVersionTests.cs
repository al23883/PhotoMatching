using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;

namespace Veriworn.Tests;

/// <summary>Opening an old version of an issued report: exactly what was issued then, never today's.</summary>
public class ReportVersionTests
{
    private static string Snapshot(string headline) =>
        $$"""{"title":"","headline":"{{headline}}","keyEvidence":[],"summary":[],"evidence":[],"games":[],"notes":[],"differences":[]}""";

    private static async Task<ShirtReportService> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic" });
        db.ShirtReports.Add(new ShirtReport { Id = 1, ShirtId = 10, CompanyId = 1, Reference = "TM-000001", Issue = 2, SnapshotJson = Snapshot("Grade 9"), SignatureFileId = 5, Issues =
        [
            new() { Issue = 1, SnapshotJson = Snapshot("Grade 8") },
            new() { Issue = 2, SnapshotJson = Snapshot("Grade 9"), SignatureFileId = 5 },
        ] });
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new ShirtReportService(db, null!, null!, null!, null!, null!);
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

    [Theory]
    [InlineData("TM-000001", 3)]
    [InlineData("TM-000001", 0)]
    [InlineData("TM-999999", 1)]
    public async Task A_version_that_was_never_issued_is_not_found(string reference, int version) =>
        Assert.NotNull((await (await SeedAsync()).VerifyAsync(reference, version)).Error);
}
