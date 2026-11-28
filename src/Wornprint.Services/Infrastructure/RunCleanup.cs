using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;

namespace Wornprint.Services.Infrastructure;

/// <summary>Deletes investigation runs and everything recorded under them.</summary>
public static class RunCleanup
{
    public static async Task DeleteRunsAsync(this WornprintDbContext db, IQueryable<InvestigationRun> runs)
    {
        var ids = await runs.Select(r => r.Id).ToListAsync();
        await db.FeatureFindings.Where(f => ids.Contains(f.Comparison!.Sighting!.RunId)).ExecuteDeleteAsync();
        await db.Comparisons.Where(c => ids.Contains(c.Sighting!.RunId)).ExecuteDeleteAsync();
        await db.Sightings.Where(s => ids.Contains(s.RunId)).ExecuteDeleteAsync();
        await db.ImageScans.Where(s => ids.Contains(s.RunId)).ExecuteDeleteAsync();
        await db.Runs.Where(r => ids.Contains(r.Id)).ExecuteDeleteAsync();
    }
}
