using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Auditing;

public sealed class AuditSubjects(VeriwornDbContext db, ICurrentCompany currentCompany) : IAuditSubjects
{
    public async Task<AuditSubjectName?> FindAsync(AuditSubject subject, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        if (subject == AuditSubject.User)
            return await db.Users.Where(u => u.Id == id).Select(u => new AuditSubjectName(u.Email, null)).FirstOrDefaultAsync();
        if (!int.TryParse(id, out var n)) return null;
        // Anything of another company's is left unnamed: asking for it fails, and the log mustn't mix companies up.
        var cid = currentCompany.Id;
        return subject switch
        {
            AuditSubject.Shirt => await db.Shirts.Where(s => s.Id == n && s.CompanyId == cid)
                .Select(s => new AuditSubjectName(s.Title, s.Id)).FirstOrDefaultAsync(),
            AuditSubject.Run => await db.Runs.Where(r => r.Id == n && r.CompanyId == cid)
                .Select(r => new AuditSubjectName(r.Shirt!.Title, r.ShirtId)).FirstOrDefaultAsync(),
            AuditSubject.Comparison => await db.Comparisons.Where(c => c.Id == n && c.Sighting!.Run!.CompanyId == cid)
                .Select(c => new AuditSubjectName(c.Sighting!.Run!.Shirt!.Title, c.Sighting.Run.ShirtId)).FirstOrDefaultAsync(),
            AuditSubject.ShirtImage => await db.ShirtImages.Where(i => i.Id == n && i.Shirt!.CompanyId == cid)
                .Select(i => new AuditSubjectName(i.Shirt!.Title, i.ShirtId)).FirstOrDefaultAsync(),
            AuditSubject.Feature => await db.ShirtFeatures.Where(f => f.Id == n && f.Shirt!.CompanyId == cid)
                .Select(f => new AuditSubjectName(f.Shirt!.Title, f.ShirtId)).FirstOrDefaultAsync(),
            AuditSubject.Library => await db.Libraries.Where(l => l.Id == n && l.CompanyId == cid)
                .Select(l => new AuditSubjectName(l.Name, null)).FirstOrDefaultAsync(),
            AuditSubject.SourceImage => await db.SourceImages.Where(i => i.Id == n && i.Library!.CompanyId == cid)
                .Select(i => new AuditSubjectName(i.ExternalKey, null)).FirstOrDefaultAsync(),
            // The rest are only used by site admins, outside a company.
            AuditSubject.Company => await db.Companies.Where(c => c.Id == n)
                .Select(c => new AuditSubjectName(c.Name, null)).FirstOrDefaultAsync(),
            AuditSubject.Player => await db.Players.Where(p => p.PlayerId == n)
                .Select(p => new AuditSubjectName(p.Name, null)).FirstOrDefaultAsync(),
            AuditSubject.Lookup => await db.Lookups.Where(l => l.Id == n)
                .Select(l => new AuditSubjectName(l.Value, null)).FirstOrDefaultAsync(),
            _ => null,
        };
    }
}
