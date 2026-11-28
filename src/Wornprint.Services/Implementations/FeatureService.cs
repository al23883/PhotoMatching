using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Features;

namespace Wornprint.Services.Implementations;

public sealed class FeatureService(WornprintDbContext db, ICurrentUser currentUser) : IFeatureService
{
    public async Task<ServiceResult<ApiFeatureResponse>> UpdateAsync(int id, ApiFeatureRequest request)
    {
        var f = await FindAsync(id);
        if (f is null) return ServiceError.NotFound();
        f.Apply(request);
        await db.SaveChangesAsync();
        return f.ToResponse();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var f = await FindAsync(id);
        if (f is null) return ServiceError.NotFound();
        // Findings that referenced it keep their text but lose the link.
        await db.FeatureFindings.Where(x => x.ShirtFeatureId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.ShirtFeatureId, (int?)null));
        db.ShirtFeatures.Remove(f);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>The feature, if its shirt belongs to one of the user's companies.</summary>
    private async Task<ShirtFeature?> FindAsync(int id)
    {
        var f = await db.ShirtFeatures.Include(x => x.Shirt).FirstOrDefaultAsync(x => x.Id == id);
        return f is not null && await db.IsMemberAsync(currentUser.Id, f.Shirt!.CompanyId) ? f : null;
    }
}
