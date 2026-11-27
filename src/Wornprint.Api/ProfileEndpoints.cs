using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Vision;
using Wornprint.Data;

namespace Wornprint.Api;

/// <summary>
/// The signed-in user's own profile: their name, their saved signatures (several are allowed, one is the default),
/// and whether new reports are signed automatically. Logos and branding belong to the company (see CompanyEndpoints).
/// </summary>
public static class ProfileEndpoints
{
    private const long MaxUpload = 5 * 1024 * 1024;
    private const int MaxSignatureEdge = 1400;

    public record ProfileInput(string? DisplayName, bool UseDefaultSignature);
    public record SignatureInput(string? Label, string? SignerName, string? SignerRole, bool IsDefault);

    public static void MapProfileEndpoints(this WebApplication app)
    {
        var g = app.MapGroup("/api/profile").RequireAuthorization();

        g.MapGet("", async (ClaimsPrincipal principal, WornprintDbContext db) =>
        {
            var uid = principal.Uid();
            var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
            return Results.Ok(await ProfileAsync(u, db));
        });

        g.MapPut("", async (ProfileInput input, ClaimsPrincipal principal, WornprintDbContext db) =>
        {
            var uid = principal.Uid();
            var u = await db.Users.FirstAsync(x => x.Id == uid);
            u.DisplayName = Clean(input.DisplayName, 100);
            u.UseDefaultSignature = input.UseDefaultSignature;
            await db.SaveChangesAsync();
            return Results.Ok(await ProfileAsync(u, db));
        });

        // ---- Signatures ----
        g.MapGet("/signatures/{id:int}/file", async (int id, ClaimsPrincipal principal, WornprintDbContext db) =>
        {
            var uid = principal.Uid();
            var s = await db.Signatures.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == uid);
            return s is null ? Results.NotFound() : Results.File(s.Image, s.ContentType);
        });

        // Add a signature: an uploaded image ("file", optionally with its paper background removed) or one drawn on
        // the page ("drawn": a PNG data URL).
        g.MapPost("/signatures", async (HttpRequest request, ClaimsPrincipal principal, WornprintDbContext db) =>
        {
            var form = await request.ReadFormAsync();
            byte[]? png; string? error;
            var drawn = form["drawn"].ToString();
            if (!string.IsNullOrEmpty(drawn))
            {
                const string prefix = "data:image/png;base64,";
                if (!drawn.StartsWith(prefix)) return Results.BadRequest("The drawn signature couldn't be read. Please try again.");
                byte[] raw;
                try { raw = Convert.FromBase64String(drawn[prefix.Length..]); }
                catch (FormatException) { return Results.BadRequest("The drawn signature couldn't be read. Please try again."); }
                (png, error) = BrandingImage.Prepare(raw, MaxSignatureEdge, removeBackground: false);
            }
            else (png, error) = await ReadImageAsync(form.Files.FirstOrDefault(), MaxSignatureEdge,
                removeBackground: form["removeBackground"].ToString() != "false");
            if (png is null) return Results.BadRequest(error);

            var uid = principal.Uid();
            var hasAny = await db.Signatures.AnyAsync(x => x.OwnerId == uid);
            var makeDefault = !hasAny || form["isDefault"].ToString() == "true";
            if (makeDefault) await db.Signatures.Where(x => x.OwnerId == uid).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false));
            db.Signatures.Add(new UserSignature
            {
                OwnerId = uid!,
                Label = Clean(form["label"], 100) ?? "Signature",
                SignerName = Clean(form["signerName"], 150),
                SignerRole = Clean(form["signerRole"], 150),
                Image = png, ContentType = "image/png", IsDefault = makeDefault,
            });
            await db.SaveChangesAsync();
            var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
            return Results.Ok(await ProfileAsync(u, db));
        }).DisableAntiforgery();

        g.MapPut("/signatures/{id:int}", async (int id, SignatureInput input, ClaimsPrincipal principal, WornprintDbContext db) =>
        {
            var uid = principal.Uid();
            var s = await db.Signatures.FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == uid);
            if (s is null) return Results.NotFound();
            s.Label = Clean(input.Label, 100) ?? "Signature";
            s.SignerName = Clean(input.SignerName, 150);
            s.SignerRole = Clean(input.SignerRole, 150);
            if (input.IsDefault && !s.IsDefault)
            {
                await db.Signatures.Where(x => x.OwnerId == uid && x.Id != id).ExecuteUpdateAsync(x => x.SetProperty(y => y.IsDefault, false));
                s.IsDefault = true;
            }
            await db.SaveChangesAsync();
            var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
            return Results.Ok(await ProfileAsync(u, db));
        });

        g.MapDelete("/signatures/{id:int}", async (int id, ClaimsPrincipal principal, WornprintDbContext db) =>
        {
            var uid = principal.Uid();
            var s = await db.Signatures.FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == uid);
            if (s is null) return Results.NotFound();
            db.Signatures.Remove(s);
            await db.SaveChangesAsync();
            // Removing the default makes the newest remaining one the default.
            if (s.IsDefault)
            {
                var next = await db.Signatures.Where(x => x.OwnerId == uid).OrderByDescending(x => x.CreatedUtc).FirstOrDefaultAsync();
                if (next is not null) { next.IsDefault = true; await db.SaveChangesAsync(); }
            }
            var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
            return Results.Ok(await ProfileAsync(u, db));
        });
    }

    private static async Task<object> ProfileAsync(AppUser u, WornprintDbContext db) => new
    {
        u.Email,
        u.DisplayName,
        u.UseDefaultSignature,
        Signatures = await db.Signatures.Where(x => x.OwnerId == u.Id)
            .OrderByDescending(x => x.IsDefault).ThenBy(x => x.CreatedUtc)
            .Select(x => new { x.Id, x.Label, x.SignerName, x.SignerRole, x.IsDefault, x.CreatedUtc })
            .ToListAsync(),
    };

    private static string? Clean(string? s, int max)
    {
        s = s?.Trim();
        return string.IsNullOrEmpty(s) ? null : s.Length > max ? s[..max] : s;
    }

    private static async Task<(byte[]? Png, string? Error)> ReadImageAsync(IFormFile? file, int maxEdge, bool removeBackground)
    {
        if (file is null || file.Length == 0) return (null, "Choose an image file to upload.");
        if (file.Length > MaxUpload) return (null, "That image is too large. Please use one under 5 MB.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return BrandingImage.Prepare(ms.ToArray(), maxEdge, removeBackground);
    }

}
