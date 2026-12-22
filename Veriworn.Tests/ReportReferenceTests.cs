using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Helpers;

namespace Veriworn.Tests;

/// <summary>The public verify page can't be walked through by trying the next report number.</summary>
public class ReportReferenceTests
{
    private static string Snapshot => """{"title":"","headline":"Grade 9","keyEvidence":[],"summary":[],"evidence":[],"games":[],"notes":[],"differences":[]}""";

    [Fact]
    public void A_new_reference_is_the_number_then_a_random_code()
    {
        var made = Enumerable.Range(0, 200).Select(_ => ReportReference.New("TM-", 123)).ToList();
        Assert.All(made, r => Assert.Matches(new Regex("^TM-000123-[2-9A-HJ-NP-Z]{4}-[2-9A-HJ-NP-Z]{4}$"), r));
        Assert.Equal(made.Count, made.Distinct().Count());
        Assert.True(ReportReference.New("PARTNERCO-", 999999).Length <= 40);   // the longest prefix still fits the column
    }

    private static async Task<ShirtReportService> SeedAsync()
    {
        var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Companies.Add(new Company { Id = 1, Name = "Iconic", Slug = "iconic" });
        db.ShirtReports.AddRange(
            new ShirtReport { Id = 1, ShirtId = 10, CompanyId = 1, Reference = "TM-000001", Issue = 1, SnapshotJson = Snapshot },
            new ShirtReport { Id = 2, ShirtId = 11, CompanyId = 1, Reference = "TM-000002-K7QF-9XM2", Issue = 1, SnapshotJson = Snapshot });
        await db.SaveChangesAsync();
        return new ShirtReportService(db, null!, null!, null!, null!, null!);
    }

    [Theory]
    [InlineData("TM-000002-K7QF-9XM2", true)]
    [InlineData(" tm-000002-k7qf-9xm2 ", true)]   // as typed
    [InlineData("TM-000002-K7QF 9XM2", false)]
    [InlineData("TM-000002", false)]              // the number alone no longer opens it
    [InlineData("TM-000002-K7QF-9XM3", false)]
    [InlineData("TM-000001", true)]               // reports issued before the code still open with what is printed on them
    public async Task Only_the_whole_reference_opens_a_report(string typed, bool opens) =>
        Assert.Equal(opens, (await (await SeedAsync()).VerifyAsync(typed)).Error is null);
}
