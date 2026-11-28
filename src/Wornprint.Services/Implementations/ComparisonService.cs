using Microsoft.EntityFrameworkCore;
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
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
