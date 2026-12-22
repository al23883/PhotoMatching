using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Services.Auditing;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Audit;

namespace Veriworn.Services;

public sealed class ShirtActivityService(VeriwornDbContext db, ICurrentCompany currentCompany, AuditNotes notes) : IShirtActivityService
{
    public async Task<ServiceResult> RecordAsync(int shirtId, ApiShirtActivityRequest request)
    {
        if (!await db.Shirts.AnyAsync(s => s.Id == shirtId && s.CompanyId == currentCompany.Id)) return ServiceError.NotFound();
        if (request.Activity == ShirtActivity.StepOpened)
        {
            if (request.Step is not { } step || !Enum.IsDefined(step)) return ServiceError.BadRequest("Say which step was opened.");
            notes.Set(AuditArea.Setup, "Setup step opened", StepName(step));
            return ServiceResult.Success();
        }

        // The reference and version come from the report itself, not from what the browser says.
        var report = await db.ShirtReports.AsNoTracking().Where(r => r.ShirtId == shirtId && r.Issue > 0)
            .Select(r => new { r.Reference, r.Issue }).FirstOrDefaultAsync();
        var which = report is null ? "No issued report" : AuditWording.Report(report.Reference, report.Issue);
        switch (request.Activity)
        {
            case ShirtActivity.ReportDownloaded:
                notes.Set(AuditArea.Reports, "Report downloaded", which);
                return ServiceResult.Success();
            case ShirtActivity.CertificateDownloaded:
                // The certificate is made in the browser when it is downloaded: the first one for a version issues it.
                var again = await db.AuditEvents.AnyAsync(a => a.ShirtId == shirtId && a.Action == AuditActions.CertificateIssued && a.Outcome == which);
                notes.Set(AuditArea.Certificates, again ? AuditActions.CertificateDownloadedAgain : AuditActions.CertificateIssued, which);
                return ServiceResult.Success();
            default:
                return ServiceError.BadRequest("Unknown activity.");
        }
    }

    /// <summary>The step as its page calls it.</summary>
    private static string StepName(SetupStep step) => step switch
    {
        SetupStep.Details => "Shirt Details",
        SetupStep.Photos => "Shirt Photos",
        SetupStep.Images => "Library Images",
        SetupStep.Result => "Results",
        _ => step.ToString(),
    };
}
