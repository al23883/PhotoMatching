using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Services.Implementations;

public sealed class ShirtImageService(WornprintDbContext db, ICurrentUser currentUser) : IShirtImageService
{
    public async Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id)
    {
        var img = await FindAsync(id);
        if (img is null || !File.Exists(img.FilePath)) return ServiceError.NotFound();
        // The tag is the file's name, which changes with every edit; unchanged photos come back as 304.
        return new ApiFileResponse(ImageLoader.MediaTypeFor(img.FilePath), PhysicalPath: img.FilePath)
        {
            NoCache = true,
            ETag = Path.GetFileNameWithoutExtension(img.FilePath),
        };
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var img = await FindAsync(id);
        if (img is null) return ServiceError.NotFound();
        db.ShirtImages.Remove(img);
        // Features located on this photo lose their highlight box.
        await db.ShirtFeatures.Where(f => f.RefImageId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.RefImageId, (int?)null).SetProperty(f => f.RefBox, (string?)null));
        await db.SaveChangesAsync();
        if (File.Exists(img.FilePath)) File.Delete(img.FilePath);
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
        if (!File.Exists(img.FilePath)) return ServiceError.NotFound("The photo file is missing.");
        var edit = new PhotoEdit.Edit(request.QuarterTurns, request.X, request.Y, request.W, request.H);
        if (!edit.IsValid) return ServiceError.BadRequest("That crop doesn't fit the photo. Please try again.");
        if (edit.IsNoOp) return new ApiPhotoEditResponse(0, 0, null);

        var bytes = await File.ReadAllBytesAsync(img.FilePath);
        byte[] edited;
        try { edited = PhotoEdit.Apply(bytes, edit); }
        catch (Exception) { return ServiceError.BadRequest("That photo couldn't be edited."); }

        // Save the new photo under a new name (so browsers don't show a cached copy) and keep the original.
        var folder = Path.GetDirectoryName(img.FilePath)!;
        var newPath = Path.Combine(folder, $"{Guid.NewGuid():N}.jpg");
        await File.WriteAllBytesAsync(newPath, edited);
        var originals = Directory.CreateDirectory(Path.Combine(folder, "originals")).FullName;
        var oldPath = img.FilePath;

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
        img.FilePath = newPath;
        await db.SaveChangesAsync();

        try { File.Move(oldPath, Path.Combine(originals, Path.GetFileName(oldPath)), overwrite: true); }
        catch (IOException) { /* the edit stands; the original just stays where it was */ }
        return new ApiPhotoEditResponse(moved, cutOff, landmarksKept);
    }

    /// <summary>The photo (with its shirt), if the shirt belongs to one of the user's companies.</summary>
    private async Task<ShirtImage?> FindAsync(int id)
    {
        var img = await db.ShirtImages.Include(i => i.Shirt).FirstOrDefaultAsync(i => i.Id == id);
        return img is not null && await db.IsMemberAsync(currentUser.Id, img.Shirt!.CompanyId) ? img : null;
    }
}
