using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Vision;
using Wornprint.Data;

namespace Wornprint.Api;

/// <summary>
/// Companies: the user's own list and switching between them, plus each company's settings (details, contact,
/// colours, logo, report and certificate templates) and its members. Members can read the settings (the report
/// builder needs them); owners and admins of the company, and site admins, can change them.
/// </summary>
public static partial class CompanyEndpoints
{
    private const long MaxUpload = 5 * 1024 * 1024;
    private const int MaxLogoEdge = 1200;
    private const int MaxTemplateChars = 200_000;

    public record CompanyCreateInput(string Name);
    public record CompanyDetailsInput(string Name, string? LegalName, string? Tagline, string? RegistrationNumber,
        string? Email, string? Phone, string? Website, string? Address, string? PrimaryColor, string? SecondaryColor);
    public record TemplatesInput(JsonElement? Report, JsonElement? Certificate);
    public record MemberAddInput(string Email, CompanyRole Role = CompanyRole.Member);
    public record MemberRoleInput(CompanyRole Role);

    public static void MapCompanyEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/companies").RequireAuthorization();

        // ---- The user's companies ----
        g.MapGet("", async (ClaimsPrincipal user, WornprintDbContext db) =>
        {
            var uid = user.Uid();
            var current = await db.CurrentCompanyIdAsync(uid);
            return Results.Ok(await MyCompaniesAsync(db, uid, current));
        });

        g.MapPost("", async (CompanyCreateInput input, ClaimsPrincipal user, WornprintDbContext db) =>
        {
            var name = Clean(input.Name, 200);
            if (name is null) return Results.BadRequest("Give the company a name.");
            var c = await db.CreateCompanyAsync(name, user.Uid()!);
            return Results.Ok(new { c.Id, c.Name });
        });

        g.MapPost("/{id:int}/switch", async (int id, ClaimsPrincipal user, WornprintDbContext db) =>
        {
            var uid = user.Uid();
            if (!await db.IsMemberAsync(uid, id)) return Results.NotFound();
            await db.Users.Where(u => u.Id == uid).ExecuteUpdateAsync(s => s.SetProperty(u => u.CurrentCompanyId, id));
            return Results.Ok(await MyCompaniesAsync(db, uid, id));
        });

        // ---- Settings ----
        g.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var access = await AccessAsync(id, user, db, users);
            if (access is null) return Results.NotFound();
            var c = await db.Companies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return c is null ? Results.NotFound() : Results.Ok(Settings(c, access.Value));
        });

        g.MapPut("/{id:int}", async (int id, CompanyDetailsInput input, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            if (!CanManage(await AccessAsync(id, user, db, users))) return Results.Forbid();
            var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var name = Clean(input.Name, 200);
            if (name is null) return Results.BadRequest("The company needs a name.");
            if (!IsColour(input.PrimaryColor) || !IsColour(input.SecondaryColor))
                return Results.BadRequest("Colours must be hex values like #123D26.");
            c.Name = name;
            c.LegalName = Clean(input.LegalName, 200);
            c.Tagline = Clean(input.Tagline, 200);
            c.RegistrationNumber = Clean(input.RegistrationNumber, 100);
            c.Email = Clean(input.Email, 200);
            c.Phone = Clean(input.Phone, 50);
            c.Website = Clean(input.Website, 200);
            c.Address = Clean(input.Address, 500);
            c.PrimaryColor = Clean(input.PrimaryColor, 9)?.ToUpperInvariant();
            c.SecondaryColor = Clean(input.SecondaryColor, 9)?.ToUpperInvariant();
            await db.SaveChangesAsync();
            return Results.Ok(Settings(c, (await AccessAsync(id, user, db, users))!.Value));
        });

        // The report and certificate templates. Their shape belongs to the web app; the API only checks it is JSON.
        g.MapPut("/{id:int}/templates", async (int id, TemplatesInput input, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            if (!CanManage(await AccessAsync(id, user, db, users))) return Results.Forbid();
            var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            static string? Raw(JsonElement? e) => e is { ValueKind: JsonValueKind.Object } v ? v.GetRawText() : null;
            var report = Raw(input.Report);
            var cert = Raw(input.Certificate);
            if ((report?.Length ?? 0) > MaxTemplateChars || (cert?.Length ?? 0) > MaxTemplateChars)
                return Results.BadRequest("The template is too large to save.");
            if (input.Report.HasValue) c.ReportTemplateJson = report;
            if (input.Certificate.HasValue) c.CertificateTemplateJson = cert;
            await db.SaveChangesAsync();
            return Results.Ok(Settings(c, (await AccessAsync(id, user, db, users))!.Value));
        });

        // ---- Logo ----
        g.MapGet("/{id:int}/logo", async (int id, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users, HttpContext http) =>
        {
            if (await AccessAsync(id, user, db, users) is null) return Results.NotFound();
            var logo = await db.Companies.Where(x => x.Id == id).Select(x => new { x.LogoImage, x.LogoContentType }).FirstOrDefaultAsync();
            if (logo?.LogoImage is null) return Results.NotFound();
            http.Response.Headers.CacheControl = "private, no-cache";
            return Results.File(logo.LogoImage, logo.LogoContentType ?? "image/png");
        });

        g.MapPut("/{id:int}/logo", async (int id, HttpRequest request, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            if (!CanManage(await AccessAsync(id, user, db, users))) return Results.Forbid();
            var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            var file = (await request.ReadFormAsync()).Files.FirstOrDefault();
            if (file is null || file.Length == 0) return Results.BadRequest("Choose an image file to upload.");
            if (file.Length > MaxUpload) return Results.BadRequest("That image is too large. Please use one under 5 MB.");
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var (png, error) = BrandingImage.Prepare(ms.ToArray(), MaxLogoEdge, removeBackground: false);
            if (png is null) return Results.BadRequest(error);
            c.LogoImage = png;
            c.LogoContentType = "image/png";
            c.LogoUpdatedUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return Results.Ok(Settings(c, (await AccessAsync(id, user, db, users))!.Value));
        }).DisableAntiforgery();

        g.MapDelete("/{id:int}/logo", async (int id, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            if (!CanManage(await AccessAsync(id, user, db, users))) return Results.Forbid();
            var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return Results.NotFound();
            c.LogoImage = null;
            c.LogoContentType = null;
            c.LogoUpdatedUtc = null;
            await db.SaveChangesAsync();
            return Results.Ok(Settings(c, (await AccessAsync(id, user, db, users))!.Value));
        });

        // ---- Members ----
        g.MapGet("/{id:int}/members", async (int id, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            if (await AccessAsync(id, user, db, users) is null) return Results.NotFound();
            return Results.Ok(await MembersAsync(db, id));
        });

        // Adds someone who already has an account (they sign up first, then an admin adds them by email).
        g.MapPost("/{id:int}/members", async (int id, MemberAddInput input, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var access = await AccessAsync(id, user, db, users);
            if (!CanManage(access)) return Results.Forbid();
            if (input.Role == CompanyRole.Owner && access != CompanyRole.Owner && !await IsSiteAdminAsync(user, users))
                return Results.BadRequest("Only an owner can add another owner.");
            var target = await users.FindByEmailAsync(input.Email?.Trim() ?? "");
            if (target is null) return Results.BadRequest("There's no account with that email. Ask them to sign up first, then add them here.");
            if (await db.IsMemberAsync(target.Id, id)) return Results.BadRequest("They're already a member of this company.");
            db.CompanyMembers.Add(new CompanyMember { CompanyId = id, UserId = target.Id, Role = input.Role });
            await db.SaveChangesAsync();
            return Results.Ok(await MembersAsync(db, id));
        });

        g.MapPut("/{id:int}/members/{userId}", async (int id, string userId, MemberRoleInput input, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var access = await AccessAsync(id, user, db, users);
            if (!CanManage(access)) return Results.Forbid();
            var m = await db.CompanyMembers.FirstOrDefaultAsync(x => x.CompanyId == id && x.UserId == userId);
            if (m is null) return Results.NotFound();
            var siteAdmin = await IsSiteAdminAsync(user, users);
            if ((m.Role == CompanyRole.Owner || input.Role == CompanyRole.Owner) && access != CompanyRole.Owner && !siteAdmin)
                return Results.BadRequest("Only an owner can make or change an owner.");
            if (m.Role == CompanyRole.Owner && input.Role != CompanyRole.Owner && await OwnerCountAsync(db, id) <= 1)
                return Results.BadRequest("A company needs at least one owner. Make someone else an owner first.");
            m.Role = input.Role;
            await db.SaveChangesAsync();
            return Results.Ok(await MembersAsync(db, id));
        });

        // Removes a member. Anyone can remove themselves (leave); managing others needs owner/admin.
        g.MapDelete("/{id:int}/members/{userId}", async (int id, string userId, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var access = await AccessAsync(id, user, db, users);
            var self = userId == user.Uid();
            if (access is null) return Results.NotFound();
            if (!self && !CanManage(access)) return Results.Forbid();
            var m = await db.CompanyMembers.FirstOrDefaultAsync(x => x.CompanyId == id && x.UserId == userId);
            if (m is null) return Results.NotFound();
            if (m.Role == CompanyRole.Owner && !self && access != CompanyRole.Owner && !await IsSiteAdminAsync(user, users))
                return Results.BadRequest("Only an owner can remove an owner.");
            if (m.Role == CompanyRole.Owner && await OwnerCountAsync(db, id) <= 1)
                return Results.BadRequest("A company needs at least one owner. Make someone else an owner first.");
            if (await db.CompanyMembers.CountAsync(x => x.UserId == userId) <= 1)
                return Results.BadRequest(self ? "You can't leave your only company." : "That's their only company. Everyone must belong to at least one.");
            db.CompanyMembers.Remove(m);
            await db.SaveChangesAsync();
            return Results.Ok(await MembersAsync(db, id));
        });

        // Deletes an empty company (no shirts, libraries or reports), for its owner or a site admin.
        g.MapDelete("/{id:int}", async (int id, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users) =>
        {
            var access = await AccessAsync(id, user, db, users);
            if (access != CompanyRole.Owner) return Results.Forbid();
            if (await db.Shirts.AnyAsync(s => s.CompanyId == id) || await db.Libraries.AnyAsync(l => l.CompanyId == id) || await db.Runs.AnyAsync(r => r.CompanyId == id))
                return Results.BadRequest("Only an empty company can be deleted. Delete its shirts, photo libraries and reports first.");
            var stranded = await db.CompanyMembers.Where(m => m.CompanyId == id)
                .Where(m => !db.CompanyMembers.Any(o => o.UserId == m.UserId && o.CompanyId != id)).CountAsync();
            if (stranded > 0) return Results.BadRequest($"{stranded} member{(stranded == 1 ? " has" : "s have")} no other company. Everyone must belong to at least one.");
            await db.Companies.Where(c => c.Id == id).ExecuteDeleteAsync();
            return Results.NoContent();
        });
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// The caller's role in the company, or null if they can't see it. Site admins are treated as owners of every
    /// company (they can manage settings and members, but still only see shirts and reports of companies they belong to).
    /// </summary>
    private static async Task<CompanyRole?> AccessAsync(int id, ClaimsPrincipal user, WornprintDbContext db, UserManager<AppUser> users)
    {
        var role = await db.RoleInAsync(user.Uid(), id);
        if (role is not null) return role;
        if (await IsSiteAdminAsync(user, users) && await db.Companies.AnyAsync(c => c.Id == id)) return CompanyRole.Owner;
        return null;
    }

    private static bool CanManage(CompanyRole? r) => r is CompanyRole.Owner or CompanyRole.Admin;

    private static Task<bool> IsSiteAdminAsync(ClaimsPrincipal user, UserManager<AppUser> users) =>
        Task.FromResult(user.IsInRole(Seeder.AdminRole));

    private static Task<int> OwnerCountAsync(WornprintDbContext db, int id) =>
        db.CompanyMembers.CountAsync(m => m.CompanyId == id && m.Role == CompanyRole.Owner);

    internal static async Task<List<object>> MyCompaniesAsync(WornprintDbContext db, string? uid, int? current) =>
        (await db.CompanyMembers.Where(m => m.UserId == uid).OrderBy(m => m.Company!.Name)
            .Select(m => new { m.CompanyId, m.Company!.Name, m.Role, HasLogo = m.Company.LogoImage != null, m.Company.LogoUpdatedUtc, m.Company.PrimaryColor })
            .ToListAsync())
        .Select(m => (object)new
        {
            Id = m.CompanyId, m.Name, m.Role, m.HasLogo, LogoVersion = m.LogoUpdatedUtc?.Ticks, m.PrimaryColor,
            IsCurrent = m.CompanyId == current,
        }).ToList();

    private static async Task<object> MembersAsync(WornprintDbContext db, int id) =>
        await db.CompanyMembers.Where(m => m.CompanyId == id)
            .OrderByDescending(m => m.Role).ThenBy(m => m.User!.Email)
            .Select(m => new { m.UserId, m.User!.Email, m.User.DisplayName, m.Role, m.JoinedUtc })
            .ToListAsync();

    private static object Settings(Company c, CompanyRole access) => new
    {
        c.Id, c.Name, c.LegalName, c.Tagline, c.RegistrationNumber,
        c.Email, c.Phone, c.Website, c.Address,
        c.PrimaryColor, c.SecondaryColor,
        HasLogo = c.LogoImage is not null,
        LogoVersion = c.LogoUpdatedUtc?.Ticks,
        ReportTemplate = Parse(c.ReportTemplateJson),
        CertificateTemplate = Parse(c.CertificateTemplateJson),
        MyRole = access,
        CanManage = CanManage(access),
    };

    private static JsonElement? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { using var d = JsonDocument.Parse(json); return d.RootElement.Clone(); } catch (JsonException) { return null; }
    }

    private static bool IsColour(string? s) => string.IsNullOrWhiteSpace(s) || HexColour().IsMatch(s.Trim());

    [GeneratedRegex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
    private static partial Regex HexColour();

    private static string? Clean(string? s, int max)
    {
        s = s?.Trim();
        return string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s;
    }
}
