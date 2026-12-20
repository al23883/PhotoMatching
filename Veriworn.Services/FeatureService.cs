using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Features;

namespace Veriworn.Services;

public sealed class FeatureService(VeriwornDbContext db, ICurrentCompany currentCompany) : IFeatureService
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
        return f is not null && f.Shirt!.CompanyId == currentCompany.Id ? f : null;
    }
}
