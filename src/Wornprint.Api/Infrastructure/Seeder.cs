using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;

namespace Wornprint.Api.Infrastructure;

/// <summary>
/// Creates the admin role and the default dropdown values on first start. Each kind is seeded only while it is empty,
/// so values an admin deletes stay deleted. (The national teams are added by the AddClubCountry migration.)
/// </summary>
public static class Seeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(Roles.Admin))
            await roles.CreateAsync(new IdentityRole(Roles.Admin));

        var db = sp.GetRequiredService<WornprintDbContext>();
        var rows = new List<LookupValue>();
        if (!await db.Lookups.AnyAsync(l => l.Kind == LookupKind.KitType))
            for (var i = 0; i < LookupSeed.KitTypes.Length; i++)
                rows.Add(new LookupValue { Kind = LookupKind.KitType, Value = LookupSeed.KitTypes[i], SortOrder = i });
        if (!await db.Lookups.AnyAsync(l => l.Kind == LookupKind.Manufacturer))
            for (var i = 0; i < LookupSeed.Manufacturers.Length; i++)
                rows.Add(new LookupValue { Kind = LookupKind.Manufacturer, Value = LookupSeed.Manufacturers[i], SortOrder = i });
        if (!await db.Lookups.AnyAsync(l => l.Kind == LookupKind.ClubCountry && !l.IsCountry))
        {
            var clubs = LookupSeed.Clubs
                .DistinctBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
            var taken = (await db.Lookups.Where(l => l.Kind == LookupKind.ClubCountry).Select(l => l.Value).ToListAsync())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < clubs.Count; i++)
                if (!taken.Contains(clubs[i].Name))
                    rows.Add(new LookupValue { Kind = LookupKind.ClubCountry, Value = clubs[i].Name, Color1 = clubs[i].C1, Color2 = clubs[i].C2, SortOrder = i });
        }
        if (rows.Count > 0)
        {
            db.Lookups.AddRange(rows);
            await db.SaveChangesAsync();
        }
    }
}
