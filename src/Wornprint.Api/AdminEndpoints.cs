using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;

namespace Wornprint.Api;

public record LookupItemInput(LookupKind Kind, string Value, string? Color1, string? Color2);
public record UserUpdateInput(string? DisplayName, bool IsAdmin, string? Email = null);
// CompanyId: an existing company to add them to; otherwise NewCompanyName (or their name) starts a company they own.
public record UserCreateInput(string Email, string Password, string? DisplayName, bool IsAdmin, int? CompanyId = null, CompanyRole CompanyRole = CompanyRole.Member, string? NewCompanyName = null);
public record AdminCompanyInput(string Name, string? OwnerEmail);
public record LockInput(bool Locked);
public record PasswordInput(string NewPassword);

public static class AdminEndpoints
{
    // Dropdown values for everyone who is signed in.
    public static void MapLookupEndpoints(this WebApplication app)
    {
        app.MapGet("/api/lookups", async (WornprintDbContext db) =>
        {
            var all = await db.Lookups.OrderBy(l => l.SortOrder).ThenBy(l => l.Value).ToListAsync();
            return Results.Ok(new
            {
                KitTypes = all.Where(l => l.Kind == LookupKind.KitType).Select(l => l.Value),
                Manufacturers = all.Where(l => l.Kind == LookupKind.Manufacturer).Select(l => l.Value),
                Clubs = all.Where(l => l.Kind == LookupKind.Club).Select(l => new { l.Value, l.Color1, l.Color2 }),
            });
        }).RequireAuthorization();
    }

    // Admin-only: manage users and dropdown values.
    public static void MapAdminEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/admin").RequireAuthorization(p => p.RequireRole(Seeder.AdminRole));

        // ---- overview ----
        g.MapGet("/overview", async (WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var runsByStatus = await db.Runs.GroupBy(r => r.Status).Select(x => new { Status = x.Key, Count = x.Count() }).ToListAsync();
            var lookupsByKind = await db.Lookups.GroupBy(l => l.Kind).Select(x => new { Kind = x.Key, Count = x.Count() }).ToListAsync();
            return Results.Ok(new
            {
                Users = await users.Users.CountAsync(),
                Companies = await db.Companies.CountAsync(),
                Admins = (await users.GetUsersInRoleAsync(Seeder.AdminRole)).Count,
                Shirts = await db.Shirts.CountAsync(),
                ShirtPhotos = await db.ShirtImages.CountAsync(),
                Libraries = await db.Libraries.CountAsync(),
                SourcePhotos = await db.SourceImages.CountAsync(s => !s.Missing),
                Runs = runsByStatus.Sum(x => x.Count),
                RunsByStatus = runsByStatus.ToDictionary(x => x.Status.ToString(), x => x.Count),
                InputTokens = await db.Runs.SumAsync(r => (long?)r.InputTokens) ?? 0,
                OutputTokens = await db.Runs.SumAsync(r => (long?)r.OutputTokens) ?? 0,
                LookupsByKind = lookupsByKind.ToDictionary(x => x.Kind.ToString(), x => x.Count),
            });
        });

        // ---- users ----
        g.MapGet("/users", async (UserManager<AppUser> users, WornprintDbContext db) =>
        {
            var list = await users.Users.OrderBy(u => u.Email).ToListAsync();
            var memberships = (await db.CompanyMembers.Select(m => new { m.UserId, m.CompanyId, m.Company!.Name, m.Role }).ToListAsync())
                .ToLookup(m => m.UserId);
            var shirts = await db.Shirts.Where(s => s.OwnerId != null).GroupBy(s => s.OwnerId!)
                .Select(x => new { Id = x.Key, Count = x.Count(), Last = x.Max(s => s.CreatedUtc) }).ToDictionaryAsync(x => x.Id);
            var libs = await db.Libraries.Where(l => l.OwnerId != null).GroupBy(l => l.OwnerId!)
                .Select(x => new { Id = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count);
            var runs = await db.Runs.Where(r => r.OwnerId != null).GroupBy(r => r.OwnerId!)
                .Select(x => new { Id = x.Key, Count = x.Count(), Last = x.Max(r => r.CreatedUtc), Tokens = x.Sum(r => r.InputTokens + r.OutputTokens) })
                .ToDictionaryAsync(x => x.Id);
            var result = new List<object>();
            foreach (var u in list)
            {
                shirts.TryGetValue(u.Id, out var s);
                runs.TryGetValue(u.Id, out var r);
                var lastActive = new[] { s?.Last, r?.Last }.Max();
                result.Add(new
                {
                    u.Id, u.Email, u.DisplayName,
                    IsAdmin = await users.IsInRoleAsync(u, Seeder.AdminRole),
                    IsLocked = u.LockoutEnd is { } end && end > DateTimeOffset.UtcNow,
                    u.LockoutEnd, u.AccessFailedCount,
                    Shirts = s?.Count ?? 0,
                    Libraries = libs.GetValueOrDefault(u.Id),
                    Runs = r?.Count ?? 0,
                    Tokens = r?.Tokens ?? 0,
                    LastActiveUtc = lastActive,
                    Companies = memberships[u.Id].OrderBy(m => m.Name).Select(m => new { Id = m.CompanyId, m.Name, m.Role }),
                });
            }
            return Results.Ok(result);
        });

        g.MapPost("/users", async (UserCreateInput input, UserManager<AppUser> users, WornprintDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(input.Email) || string.IsNullOrWhiteSpace(input.Password))
                return Results.BadRequest("Email and password are required.");
            if (input.CompanyId is int pick && !await db.Companies.AnyAsync(c => c.Id == pick)) return Results.BadRequest("That company doesn't exist.");
            var email = input.Email.Trim();
            if (await users.FindByEmailAsync(email) is not null) return Results.BadRequest("A user with that email already exists.");
            var user = new AppUser { UserName = email, Email = email, DisplayName = Blank(input.DisplayName) };
            var result = await users.CreateAsync(user, input.Password);
            if (!result.Succeeded) return Results.BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));
            if (input.IsAdmin) await users.AddToRoleAsync(user, Seeder.AdminRole);
            if (input.CompanyId is int companyId)
            {
                db.CompanyMembers.Add(new CompanyMember { CompanyId = companyId, UserId = user.Id, Role = input.CompanyRole });
                await db.SaveChangesAsync();
                await db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(s => s.SetProperty(u => u.CurrentCompanyId, companyId));
            }
            else await db.CreateCompanyAsync(Blank(input.NewCompanyName) ?? user.DisplayName ?? email, user.Id);
            return Results.Ok(new { user.Id });
        });

        g.MapPost("/users/{id}/lock", async (string id, LockInput input, UserManager<AppUser> users, System.Security.Claims.ClaimsPrincipal me) =>
        {
            if (id == me.Uid() && input.Locked) return Results.BadRequest("You can't lock your own account.");
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();
            await users.SetLockoutEnabledAsync(user, true);
            await users.SetLockoutEndDateAsync(user, input.Locked ? DateTimeOffset.MaxValue : null);
            if (!input.Locked) await users.ResetAccessFailedCountAsync(user);
            return Results.NoContent();
        });

        g.MapPut("/users/{id}", async (string id, UserUpdateInput input, UserManager<AppUser> users, System.Security.Claims.ClaimsPrincipal me) =>
        {
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();
            user.DisplayName = input.DisplayName?.Trim();
            if (!string.IsNullOrWhiteSpace(input.Email) && !string.Equals(input.Email.Trim(), user.Email, StringComparison.OrdinalIgnoreCase))
            {
                var email = input.Email.Trim();
                if (await users.FindByEmailAsync(email) is not null) return Results.BadRequest("A user with that email already exists.");
                user.Email = email;
                user.UserName = email;
            }
            var upd = await users.UpdateAsync(user);
            if (!upd.Succeeded) return Results.BadRequest(string.Join(" ", upd.Errors.Select(e => e.Description)));
            var isAdmin = await users.IsInRoleAsync(user, Seeder.AdminRole);
            if (input.IsAdmin && !isAdmin) await users.AddToRoleAsync(user, Seeder.AdminRole);
            // Don't let an admin remove their own admin rights (avoid locking everyone out).
            else if (!input.IsAdmin && isAdmin && user.Id != me.Uid()) await users.RemoveFromRoleAsync(user, Seeder.AdminRole);
            return Results.NoContent();
        });

        g.MapPost("/users/{id}/password", async (string id, PasswordInput input, UserManager<AppUser> users) =>
        {
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();
            var token = await users.GeneratePasswordResetTokenAsync(user);
            var result = await users.ResetPasswordAsync(user, token, input.NewPassword);
            return result.Succeeded ? Results.NoContent() : Results.BadRequest(string.Join(" ", result.Errors.Select(e => e.Description)));
        });

        g.MapDelete("/users/{id}", async (string id, UserManager<AppUser> users, System.Security.Claims.ClaimsPrincipal me) =>
        {
            if (id == me.Uid()) return Results.BadRequest("You can't delete your own account.");
            var user = await users.FindByIdAsync(id);
            if (user is null) return Results.NotFound();
            await users.DeleteAsync(user);
            return Results.NoContent();
        });

        // ---- companies ----
        g.MapGet("/companies", async (WornprintDbContext db) => await db.Companies.OrderBy(c => c.Name).Select(c => new
        {
            c.Id, c.Name, c.CreatedUtc, c.PrimaryColor, HasLogo = c.LogoImage != null, LogoVersion = c.LogoUpdatedUtc,
            Members = c.Members.Count,
            Owners = c.Members.Where(m => m.Role == CompanyRole.Owner).Select(m => m.User!.Email),
            Shirts = db.Shirts.Count(s => s.CompanyId == c.Id),
            Libraries = db.Libraries.Count(l => l.CompanyId == c.Id),
            Runs = db.Runs.Count(r => r.CompanyId == c.Id),
        }).ToListAsync());

        g.MapPost("/companies", async (AdminCompanyInput input, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var name = Blank(input.Name);
            if (name is null) return Results.BadRequest("Give the company a name.");
            var owner = await users.FindByEmailAsync(input.OwnerEmail?.Trim() ?? "");
            if (owner is null) return Results.BadRequest("Choose an existing user to own the company.");
            var c = new Company { Name = name.Length > 200 ? name[..200] : name };
            c.Members.Add(new CompanyMember { UserId = owner.Id, Role = CompanyRole.Owner });
            db.Companies.Add(c);
            await db.SaveChangesAsync();
            return Results.Ok(new { c.Id });
        });

        // ---- lookups (dropdown values) ----
        g.MapGet("/lookups", async (WornprintDbContext db) =>
        {
            var rows = await db.Lookups.OrderBy(l => l.Kind).ThenBy(l => l.SortOrder).ThenBy(l => l.Value).ToListAsync();
            var shirts = await db.Shirts.Select(s => new { s.Club, s.KitType, s.Manufacturer }).ToListAsync();
            static Dictionary<string, int> Count(IEnumerable<string?> vals) => vals.Where(v => !string.IsNullOrWhiteSpace(v))
                .GroupBy(v => v!.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.Count(), StringComparer.OrdinalIgnoreCase);
            var used = new Dictionary<LookupKind, Dictionary<string, int>>
            {
                [LookupKind.Club] = Count(shirts.Select(s => s.Club)),
                [LookupKind.KitType] = Count(shirts.Select(s => s.KitType)),
                [LookupKind.Manufacturer] = Count(shirts.Select(s => s.Manufacturer)),
            };
            return rows.Select(l => new
            {
                l.Id, l.Kind, l.Value, l.Color1, l.Color2, l.SortOrder,
                Used = used.TryGetValue(l.Kind, out var d) ? d.GetValueOrDefault(l.Value) : 0,
            });
        });

        g.MapPost("/lookups", async (LookupItemInput input, WornprintDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(input.Value)) return Results.BadRequest("Value is required.");
            var value = input.Value.Trim();
            if (await db.Lookups.AnyAsync(l => l.Kind == input.Kind && l.Value == value)) return Results.BadRequest("That value already exists.");
            var max = await db.Lookups.Where(l => l.Kind == input.Kind).Select(l => (int?)l.SortOrder).MaxAsync() ?? -1;
            var row = new LookupValue { Kind = input.Kind, Value = value, Color1 = Blank(input.Color1), Color2 = Blank(input.Color2), SortOrder = max + 1 };
            db.Lookups.Add(row);
            await db.SaveChangesAsync();
            return Results.Ok(new { row.Id });
        });

        g.MapPut("/lookups/{id:int}", async (int id, LookupItemInput input, WornprintDbContext db) =>
        {
            var row = await db.Lookups.FindAsync(id);
            if (row is null) return Results.NotFound();
            row.Value = input.Value.Trim();
            row.Color1 = Blank(input.Color1);
            row.Color2 = Blank(input.Color2);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        g.MapDelete("/lookups/{id:int}", async (int id, WornprintDbContext db) =>
        {
            var row = await db.Lookups.FindAsync(id);
            if (row is null) return Results.NotFound();
            db.Lookups.Remove(row);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
