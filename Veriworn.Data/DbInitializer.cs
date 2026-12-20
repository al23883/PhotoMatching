using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;

namespace Veriworn.Data;

/// <summary>
/// Creates the admin role and the default dropdown values on first start. Each kind is seeded only while it is empty,
/// so values an admin deletes stay deleted. (The national teams are added by the AddClubCountry migration.)
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(Roles.Admin))
            await roles.CreateAsync(new IdentityRole(Roles.Admin));

        var db = sp.GetRequiredService<VeriwornDbContext>();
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
        await SeedReferenceTablesAsync(db);
    }

    /// <summary>
    /// The same defaults for the new reference tables (Teams, Manufacturers, KitTypes). An existing database gets these
    /// from the ReferenceDataTables migration, which copies the dropdown values; a new one runs that migration before
    /// anything is seeded, so they are added here. Countries come from the national teams the migrations add.
    /// </summary>
    private static async Task SeedReferenceTablesAsync(VeriwornDbContext db)
    {
        if (!await db.KitTypes.AnyAsync())
            db.KitTypes.AddRange(LookupSeed.KitTypes.Select((k, i) => new KitType
            {
                Name = k, SortOrder = i,
                Aliases = LookupSeed.KitTypeAliases.Where(a => a.Kit == k).Select(a => new KitTypeAlias { Name = a.Alias }).ToList(),
            }));
        if (!await db.Manufacturers.AnyAsync())
            db.Manufacturers.AddRange(LookupSeed.Manufacturers.Select((m, i) => new Manufacturer { Name = m, SortOrder = i }));
        if (!await db.Teams.AnyAsync(t => !t.IsNational))
        {
            var taken = (await db.Teams.Select(t => t.Name).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var clubs = LookupSeed.Clubs.DistinctBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
            for (var i = 0; i < clubs.Count; i++)
                if (!taken.Contains(clubs[i].Name))
                    db.Teams.Add(new Team { Name = clubs[i].Name, Color1 = clubs[i].C1, Color2 = clubs[i].C2, SortOrder = i });
        }
        await db.SaveChangesAsync();
    }
}
