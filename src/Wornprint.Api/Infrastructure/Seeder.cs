using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;

namespace Wornprint.Api.Infrastructure;

/// <summary>Creates the admin role and the default dropdown values on first start.</summary>
public static class Seeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(Roles.Admin))
            await roles.CreateAsync(new IdentityRole(Roles.Admin));

        var db = sp.GetRequiredService<WornprintDbContext>();
        if (!await db.Lookups.AnyAsync())
        {
            var rows = new List<LookupValue>();
            for (var i = 0; i < LookupSeed.KitTypes.Length; i++)
                rows.Add(new LookupValue { Kind = LookupKind.KitType, Value = LookupSeed.KitTypes[i], SortOrder = i });
            for (var i = 0; i < LookupSeed.Manufacturers.Length; i++)
                rows.Add(new LookupValue { Kind = LookupKind.Manufacturer, Value = LookupSeed.Manufacturers[i], SortOrder = i });
            var clubs = LookupSeed.Clubs
                .DistinctBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
            for (var i = 0; i < clubs.Count; i++)
                rows.Add(new LookupValue { Kind = LookupKind.Club, Value = clubs[i].Name, Color1 = clubs[i].C1, Color2 = clubs[i].C2, SortOrder = i });
            db.Lookups.AddRange(rows);
            await db.SaveChangesAsync();
        }
    }
}
