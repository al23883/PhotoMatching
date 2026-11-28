using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Implementations;

public sealed class AdminLookupService(WornprintDbContext db) : IAdminLookupService
{
    public async Task<List<ApiAdminLookupResponse>> ListAsync()
    {
        var rows = await db.Lookups.OrderBy(l => l.Kind).ThenBy(l => l.SortOrder).ThenBy(l => l.Value).ToListAsync();
        var shirts = await db.Shirts.Select(s => new { s.Club, s.KitType, s.Manufacturer }).ToListAsync();
        var used = new Dictionary<LookupKind, Dictionary<string, int>>
        {
            [LookupKind.Club] = CountUses(shirts.Select(s => s.Club)),
            [LookupKind.KitType] = CountUses(shirts.Select(s => s.KitType)),
            [LookupKind.Manufacturer] = CountUses(shirts.Select(s => s.Manufacturer)),
        };
        return rows.Select(l => l.ToAdminResponse(used.TryGetValue(l.Kind, out var d) ? d.GetValueOrDefault(l.Value) : 0)).ToList();
    }

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiLookupItemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Value)) return ServiceError.BadRequest("Value is required.");
        var value = request.Value.Trim();
        if (await db.Lookups.AnyAsync(l => l.Kind == request.Kind && l.Value == value)) return ServiceError.BadRequest("That value already exists.");
        var max = await db.Lookups.Where(l => l.Kind == request.Kind).Select(l => (int?)l.SortOrder).MaxAsync() ?? -1;
        var row = new LookupValue { Kind = request.Kind, Value = value, Color1 = Text.Clean(request.Color1), Color2 = Text.Clean(request.Color2), SortOrder = max + 1 };
        db.Lookups.Add(row);
        await db.SaveChangesAsync();
        return new ApiIdResponse(row.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ApiLookupItemRequest request)
    {
        var row = await db.Lookups.FindAsync(id);
        if (row is null) return ServiceError.NotFound();
        row.Value = request.Value.Trim();
        row.Color1 = Text.Clean(request.Color1);
        row.Color2 = Text.Clean(request.Color2);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var row = await db.Lookups.FindAsync(id);
        if (row is null) return ServiceError.NotFound();
        db.Lookups.Remove(row);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>How many shirts use each value (ignoring case and surrounding spaces).</summary>
    private static Dictionary<string, int> CountUses(IEnumerable<string?> values) => values.Where(v => !string.IsNullOrWhiteSpace(v))
        .GroupBy(v => v!.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.Count(), StringComparer.OrdinalIgnoreCase);
}
