using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Comparisons;

namespace Wornprint.Services.Implementations;

public sealed class ComparisonService(WornprintDbContext db, ICurrentUser currentUser) : IComparisonService
{
    public async Task<ServiceResult> ReviewAsync(int id, ApiReviewRequest request)
    {
        var c = await db.Comparisons.Include(x => x.Sighting!).ThenInclude(s => s.Run).FirstOrDefaultAsync(x => x.Id == id);
        if (c is null || !await db.IsMemberAsync(currentUser.Id, c.Sighting!.Run!.CompanyId)) return ServiceError.NotFound();
        c.Review = request.Review;
        c.ReviewNote = request.Note;
        // Who decided, and when: shown beside the decision and in the accuracy page.
        var me = await db.Users.AsNoTracking().Where(u => u.Id == currentUser.Id).Select(u => new { u.DisplayName, u.Email }).FirstOrDefaultAsync();
        c.ReviewedBy = c.Review == ReviewStatus.Unreviewed ? null : me is null ? currentUser.Id : string.IsNullOrWhiteSpace(me.DisplayName) ? me.Email : $"{me.DisplayName} ({me.Email})";
        c.ReviewedUtc = c.Review == ReviewStatus.Unreviewed ? null : DateTime.UtcNow;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
