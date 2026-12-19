using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Services.Implementations;

public sealed class SourceImageService(WornprintDbContext db, ImageLoader images, IFileService files, ICurrentUser currentUser) : ISourceImageService
{
    public async Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id)
    {
        var img = await db.SourceImages.Include(i => i.Library).FirstOrDefaultAsync(i => i.Id == id);
        if (img is null || !await db.IsMemberAsync(currentUser.Id, img.Library!.CompanyId)) return ServiceError.NotFound();
        return await files.SendAsync(img.FileId);
    }

    public async Task<ServiceResult> SetViewAsync(int id, ApiSetSourceImageViewRequest request)
    {
        if (request.View is { } view && !Enum.IsDefined(view)) return ServiceError.BadRequest("Choose a view from the list.");
        var mine = db.MyCompanyIds(currentUser.Id);
        var img = await db.SourceImages.FirstOrDefaultAsync(i => i.Id == id && mine.Contains(i.Library!.CompanyId));
        if (img is null) return ServiceError.NotFound();
        img.View = request.View;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiFileResponse>> CropAsync(ApiCropRequest request)
    {
        var mine = db.MyCompanyIds(currentUser.Id);
        var id = request.Id;
        var fileId = request.Kind switch
        {
            "source" => await db.SourceImages.Where(i => i.Id == id && mine.Contains(i.Library!.CompanyId)).Select(i => i.FileId).FirstOrDefaultAsync(),
            "shirt" => await db.ShirtImages.Where(i => i.Id == id && mine.Contains(i.Shirt!.CompanyId)).Select(i => (int?)i.FileId).FirstOrDefaultAsync(),
            _ => null,
        };
        if (fileId is not int file) return ServiceError.NotFound();
        if (Boxes.Parse(request.Box) is not { } b || !Boxes.InRange(b)) return ServiceError.BadRequest("box must be x,y,w,h in thousandths.");
        PreparedImage img;
        try
        {
            img = request.Mode switch
            {
                "negative" => images.Crop(file, b, enhance: true, minLongEdge: 900, negative: true),
                "enhanced" => images.Crop(file, b, enhance: true, minLongEdge: 900),
                _ => images.Crop(file, b, enhance: false, minLongEdge: 900),
            };
        }
        catch (Wornprint.Core.Storage.StoredFileMissingException) { return ServiceError.NotFound(); }
        return new ApiFileResponse(img.MediaType, Content: Convert.FromBase64String(img.Base64));
    }
}
