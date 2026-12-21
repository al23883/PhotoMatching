using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.ShirtImages;
using Veriworn.Services.Storage;

namespace Veriworn.Services;

public sealed class ShirtImageService(VeriwornDbContext db, IFileStore files, IFileService fileService, ICurrentUser currentUser, ICurrentCompany currentCompany) : IShirtImageService
{
    public async Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id)
    {
        var img = await FindAsync(id);
        if (img is null) return ServiceError.NotFound();
        // An edit stores a new file, so the ETag (the file's hash) changes with every edit; unchanged photos come back as 304.
        return await fileService.SendAsync(img.FileId, noCache: true);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var img = await FindAsync(id);
        if (img is null) return ServiceError.NotFound();
        db.ShirtImages.Remove(img);
        img.Shirt!.PhotosChangedUtc = DateTime.UtcNow;
        // Features located on this photo lose their highlight box.
        await db.ShirtFeatures.Where(f => f.RefImageId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.RefImageId, (int?)null).SetProperty(f => f.RefBox, (string?)null));
        await db.SaveChangesAsync();
        await files.DeleteAsync(img.FileId);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetDefaultAsync(int id)
    {
        var img = await FindAsync(id);
        if (img is null) return ServiceError.NotFound();
        await db.ShirtImages.Where(i => i.ShirtId == img.ShirtId && i.Id != id && i.IsDefault)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.IsDefault, false));
        img.IsDefault = true;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiPhotoEditResponse>> EditAsync(int id, ApiPhotoEditRequest request)
    {
        var img = await FindAsync(id);
        if (img is null) return ServiceError.NotFound();
        var bytes = await files.ReadAsync(img.FileId);
        if (bytes is null) return ServiceError.NotFound("The photo file is missing.");
        var edit = new PhotoEdit.Edit(request.QuarterTurns, request.X, request.Y, request.W, request.H);
        if (!edit.IsValid) return ServiceError.BadRequest("That crop doesn't fit the photo. Please try again.");
        if (edit.IsNoOp) return new ApiPhotoEditResponse(0, 0, null);

        byte[] edited;
        try { edited = PhotoEdit.Apply(bytes, edit); }
        catch (Exception) { return ServiceError.BadRequest("That photo couldn't be edited."); }

        // The edited photo is stored as a new file (so browsers don't show a cached copy); the original is kept, still
        // filed under the shirt, and goes when the shirt does.
        var original = await files.InfoAsync(img.FileId);
        img.File = files.Add(edited, Path.ChangeExtension(img.OriginalFileName, ".jpg"), "image/jpeg", StoredFileKind.ShirtPhoto,
            img.Shirt!.CompanyId, shirtId: img.ShirtId, ownerId: currentUser.Id, description: original is null ? null : $"Edited from file {original.Id}");

        // Move the boxes.
        int moved = 0, cutOff = 0;
        foreach (var f in await db.ShirtFeatures.Where(f => f.RefImageId == id).ToListAsync())
        {
            var box = PhotoEdit.MoveBox(f.RefBox, edit);
            if (box is null) { f.RefBox = null; f.RefImageId = null; cutOff++; }
            else { f.RefBox = box; moved++; }
        }
        int? landmarksKept = null;
        if (LandmarkSet.Parse(img.Shirt!.LandmarksJson) is { ImageId: { } lmImage } lm && lmImage == id)
        {
            var next = lm with { Logo = PhotoEdit.MoveBox(lm.Logo, edit), Crest = PhotoEdit.MoveBox(lm.Crest, edit), Sponsor = PhotoEdit.MoveBox(lm.Sponsor, edit) };
            landmarksKept = new[] { next.Logo, next.Crest, next.Sponsor }.Count(b => b is not null);
            img.Shirt.LandmarksJson = landmarksKept > 0 ? next.ToJson() : null;
        }
        await db.SaveChangesAsync();
        return new ApiPhotoEditResponse(moved, cutOff, landmarksKept);
    }

    /// <summary>The photo (with its shirt), if the shirt belongs to one of the user's companies.</summary>
    private async Task<ShirtImage?> FindAsync(int id)
    {
        var img = await db.ShirtImages.Include(i => i.Shirt).FirstOrDefaultAsync(i => i.Id == id);
        return img is not null && img.Shirt!.CompanyId == currentCompany.Id ? img : null;
    }
}
