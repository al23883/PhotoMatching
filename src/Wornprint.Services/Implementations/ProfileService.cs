using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Vision;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Profile;

namespace Wornprint.Services.Implementations;

public sealed class ProfileService(WornprintDbContext db, FileStore files, IFileService fileService, ICurrentUser currentUser) : IProfileService
{
    private const long MaxUpload = 5 * 1024 * 1024;
    private const int MaxSignatureEdge = 1400;
    private const string DrawnPrefix = "data:image/png;base64,";
    private const string DrawnUnreadable = "The drawn signature couldn't be read. Please try again.";

    public async Task<ApiProfileResponse> GetAsync()
    {
        var uid = currentUser.Id;
        var u = await db.Users.AsNoTracking().FirstAsync(x => x.Id == uid);
        return await ProfileAsync(u);
    }

    public async Task<ApiProfileResponse> UpdateAsync(ApiUpdateProfileRequest request)
    {
        var uid = currentUser.Id;
        var u = await db.Users.FirstAsync(x => x.Id == uid);
        u.DisplayName = Text.Clean(request.DisplayName, 100);
        u.UseDefaultSignature = request.UseDefaultSignature;
        await db.SaveChangesAsync();
        return await ProfileAsync(u);
    }

    public async Task<ServiceResult<ApiFileResponse>> GetSignatureFileAsync(int id)
    {
        var uid = currentUser.Id;
        var s = await db.Signatures.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == uid);
        if (s is null) return ServiceError.NotFound();
        return await fileService.SendAsync(s.FileId);
    }

    public async Task<ServiceResult<ApiProfileResponse>> AddSignatureAsync(ApiAddSignatureRequest request)
    {
        byte[]? png; string? error;
        if (!string.IsNullOrEmpty(request.Drawn))
        {
            if (!request.Drawn.StartsWith(DrawnPrefix)) return ServiceError.BadRequest(DrawnUnreadable);
            byte[] raw;
            try { raw = Convert.FromBase64String(request.Drawn[DrawnPrefix.Length..]); }
            catch (FormatException) { return ServiceError.BadRequest(DrawnUnreadable); }
            (png, error) = BrandingImage.Prepare(raw, MaxSignatureEdge, removeBackground: false);
        }
        else (png, error) = await ReadImageAsync(request.File, MaxSignatureEdge, request.RemoveBackground);
        if (png is null) return ServiceError.BadRequest(error ?? "That image couldn't be used.");

        var uid = currentUser.Id;
        var hasAny = await db.Signatures.AnyAsync(x => x.OwnerId == uid);
        var makeDefault = !hasAny || request.IsDefault;
        if (makeDefault) await db.Signatures.Where(x => x.OwnerId == uid).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false));
        // A signature is the person's own, not a company's: it goes with them from company to company.
        var file = await files.SaveAsync(png, "signature.png", "image/png", StoredFileKind.UserSignature, companyId: null, ownerId: uid);
        db.Signatures.Add(new UserSignature
        {
            OwnerId = uid!,
            Label = Text.Clean(request.Label, 100) ?? "Signature",
            SignerName = Text.Clean(request.SignerName, 150),
            SignerRole = Text.Clean(request.SignerRole, 150),
            FileId = file.Id, IsDefault = makeDefault,
        });
        await db.SaveChangesAsync();
        return await GetAsync();
    }

    public async Task<ServiceResult<ApiProfileResponse>> UpdateSignatureAsync(int id, ApiUpdateSignatureRequest request)
    {
        var uid = currentUser.Id;
        var s = await db.Signatures.FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == uid);
        if (s is null) return ServiceError.NotFound();
        s.Label = Text.Clean(request.Label, 100) ?? "Signature";
        s.SignerName = Text.Clean(request.SignerName, 150);
        s.SignerRole = Text.Clean(request.SignerRole, 150);
        if (request.IsDefault && !s.IsDefault)
        {
            await db.Signatures.Where(x => x.OwnerId == uid && x.Id != id).ExecuteUpdateAsync(x => x.SetProperty(y => y.IsDefault, false));
            s.IsDefault = true;
        }
        await db.SaveChangesAsync();
        return await GetAsync();
    }

    public async Task<ServiceResult<ApiProfileResponse>> DeleteSignatureAsync(int id)
    {
        var uid = currentUser.Id;
        var s = await db.Signatures.FirstOrDefaultAsync(x => x.Id == id && x.OwnerId == uid);
        if (s is null) return ServiceError.NotFound();
        db.Signatures.Remove(s);
        await db.SaveChangesAsync();
        await files.DeleteAsync(s.FileId);
        // Removing the default makes the newest remaining one the default.
        if (s.IsDefault)
        {
            var next = await db.Signatures.Where(x => x.OwnerId == uid).OrderByDescending(x => x.CreatedUtc).FirstOrDefaultAsync();
            if (next is not null) { next.IsDefault = true; await db.SaveChangesAsync(); }
        }
        return await GetAsync();
    }

    private async Task<ApiProfileResponse> ProfileAsync(AppUser u) => u.ToProfile(
        await db.Signatures.Where(x => x.OwnerId == u.Id)
            .OrderByDescending(x => x.IsDefault).ThenBy(x => x.CreatedUtc)
            .Select(ProfileMapper.ToSignature)
            .ToListAsync());

    private static async Task<(byte[]? Png, string? Error)> ReadImageAsync(IFormFile? file, int maxEdge, bool removeBackground)
    {
        if (file is null || file.Length == 0) return (null, "Choose an image file to upload.");
        if (file.Length > MaxUpload) return (null, "That image is too large. Please use one under 5 MB.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        return BrandingImage.Prepare(ms.ToArray(), maxEdge, removeBackground);
    }
}
