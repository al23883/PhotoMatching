using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Admin;
using Veriworn.Services.Models.Files;

namespace Veriworn.Services;

public sealed class AdminIssuedReportService(VeriwornDbContext db, IFileService files) : IAdminIssuedReportService
{
    public async Task<List<ApiAdminIssuedReportResponse>> ListAsync()
    {
        // The audit log is the list; the rest only adds names and results, which are gone once a shirt or company is deleted.
        var log = await db.ReportAuditLogs.AsNoTracking().ToListAsync();
        var shirts = await db.Shirts.AsNoTracking().Where(s => db.ReportAuditLogs.Any(l => l.ShirtId == s.Id))
            .Select(s => new { s.Id, s.Title, HasPhoto = s.Images.Any() }).ToDictionaryAsync(s => s.Id);
        var companies = await db.Companies.AsNoTracking().Select(c => new { c.Id, c.Name }).ToDictionaryAsync(c => c.Id, c => c.Name);
        var results = await db.ShirtReportIssues.AsNoTracking().Select(i => new { i.Report!.Reference, i.Issue, i.Headline })
            .ToDictionaryAsync(i => (i.Reference, i.Issue), i => i.Headline);

        return [.. log.GroupBy(l => (l.ShirtId, l.Reference)).Select(g =>
        {
            var versions = g.OrderByDescending(l => l.Issue).ToList();
            var latest = versions[0];
            var shirt = shirts.GetValueOrDefault(g.Key.ShirtId);
            return new ApiAdminIssuedReportResponse(
                g.Key.Reference, g.Key.ShirtId, shirt?.Title, shirt?.HasPhoto ?? false,
                latest.CompanyId, companies.GetValueOrDefault(latest.CompanyId),
                latest.Issue, Utc(latest.IssuedUtc),
                [.. versions.Select(l => new ApiAdminIssuedVersionResponse(l.Issue, Utc(l.IssuedUtc), l.UserEmail, l.SignerName,
                    results.GetValueOrDefault((l.Reference, l.Issue))))]);
        }).OrderByDescending(r => r.LastIssuedUtc)];
    }

    public async Task<ServiceResult<ApiFileResponse>> GetPhotoAsync(int shirtId)
    {
        // The photo the shirt is shown by everywhere else: the one picked as its main photo, else the front, else the first.
        var fileId = await db.ShirtImages.AsNoTracking()
            .Where(i => i.ShirtId == shirtId && db.ReportAuditLogs.Any(l => l.ShirtId == shirtId))
            .OrderByDescending(i => i.IsDefault).ThenByDescending(i => i.View == ShirtView.Front).ThenBy(i => i.Id)
            .Select(i => (int?)i.FileId).FirstOrDefaultAsync();
        if (fileId is null) return ServiceError.NotFound();
        return await files.SendAsync(fileId, noCache: true);
    }

    // The database doesn't keep the time zone: marked as UTC, the browser shows it in local time.
    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
