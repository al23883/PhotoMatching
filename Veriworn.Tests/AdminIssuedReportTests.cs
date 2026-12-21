using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;

namespace Veriworn.Tests;

/// <summary>Administration's list of issued reports: one entry per shirt, every version under it.</summary>
public class AdminIssuedReportTests
{
    private static readonly DateTime Day = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static ReportAuditLog Issued(int shirt, string reference, int issue, int day) => new()
    {
        ShirtId = shirt, CompanyId = 1, Reference = reference, Issue = issue, IssuedUtc = Day.AddDays(day),
        UserEmail = "ann@test.localhost", SignerName = "Ann",
    };

    private static async Task<VeriwornDbContext> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic" });
        db.Shirts.Add(new Shirt { Id = 10, CompanyId = 1, Title = "Home shirt", Images = [new() { Id = 100, FileId = 1 }] });
        db.Shirts.Add(new Shirt { Id = 11, CompanyId = 1, Title = "Never issued", Images = [new() { Id = 101, FileId = 2 }] });
        db.ShirtReports.Add(new ShirtReport { Id = 1, ShirtId = 10, CompanyId = 1, Reference = "TM-000001", Issue = 2, Issues =
        [
            new() { Issue = 1, IssuedUtc = Day, Headline = "Grade 8" }, new() { Issue = 2, IssuedUtc = Day.AddDays(5), Headline = "Grade 9" },
        ] });
        // Shirt 99 was deleted after its report was issued: only the audit log remembers it.
        db.ReportAuditLogs.AddRange(Issued(10, "TM-000001", 1, 0), Issued(10, "TM-000001", 2, 5), Issued(99, "TM-000002", 1, 3));
        await db.SaveChangesAsync();
        return db;
    }

    [Fact]
    public async Task Each_shirt_has_one_entry_with_its_versions_newest_first()
    {
        using var db = await SeedAsync();
        var list = await new AdminIssuedReportService(db, null!).ListAsync();
        Assert.Equal(["TM-000001", "TM-000002"], list.Select(r => r.Reference));   // most recently issued first
        var first = list[0];
        Assert.Equal(("Home shirt", "Iconic", 2, Day.AddDays(5)), (first.ShirtTitle, first.CompanyName, first.LatestVersion, first.LastIssuedUtc));
        Assert.True(first.HasPhoto);
        Assert.Equal([(2, "Grade 9"), (1, "Grade 8")], first.Versions.Select(v => (v.Version, v.Result!)));
    }

    [Fact]
    public async Task A_deleted_shirts_report_is_still_listed()
    {
        using var db = await SeedAsync();
        var gone = (await new AdminIssuedReportService(db, null!).ListAsync()).Single(r => r.ShirtId == 99);
        Assert.Null(gone.ShirtTitle);
        Assert.False(gone.HasPhoto);
        var version = Assert.Single(gone.Versions);
        Assert.Equal((1, "ann@test.localhost", "Ann", null), (version.Version, version.IssuedBy, version.SignerName, version.Result));
    }

    [Fact]
    public async Task Only_shirts_with_an_issued_report_give_out_their_photo()
    {
        using var db = await SeedAsync();
        Assert.NotNull((await new AdminIssuedReportService(db, null!).GetPhotoAsync(11)).Error);
    }
}
