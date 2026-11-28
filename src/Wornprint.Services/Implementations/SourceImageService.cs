using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Services.Implementations;

public sealed class SourceImageService(WornprintDbContext db, ImageLoader images, ICurrentUser currentUser) : ISourceImageService
{
    public async Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id)
    {
        var img = await db.SourceImages.Include(i => i.Library).FirstOrDefaultAsync(i => i.Id == id);
        if (img is null || !await db.IsMemberAsync(currentUser.Id, img.Library!.CompanyId) || !File.Exists(img.FilePath))
            return ServiceError.NotFound();
        return new ApiFileResponse(ImageLoader.MediaTypeFor(img.FilePath), PhysicalPath: img.FilePath);
    }

    public async Task<ServiceResult<ApiFileResponse>> CropAsync(ApiCropRequest request)
    {
        var mine = db.MyCompanyIds(currentUser.Id);
        var id = request.Id;
        var path = request.Kind switch
        {
            "source" => await db.SourceImages.Where(i => i.Id == id && mine.Contains(i.Library!.CompanyId)).Select(i => i.FilePath).FirstOrDefaultAsync(),
            "shirt" => await db.ShirtImages.Where(i => i.Id == id && mine.Contains(i.Shirt!.CompanyId)).Select(i => i.FilePath).FirstOrDefaultAsync(),
            _ => null,
        };
        if (path is null || !File.Exists(path)) return ServiceError.NotFound();
        if (Boxes.Parse(request.Box) is not { } b || !Boxes.InRange(b)) return ServiceError.BadRequest("box must be x,y,w,h in thousandths.");
        var img = request.Mode switch
        {
            "negative" => images.Crop(path, b, enhance: true, minLongEdge: 900, negative: true),
            "enhanced" => images.Crop(path, b, enhance: true, minLongEdge: 900),
            _ => images.Crop(path, b, enhance: false, minLongEdge: 900),
        };
        return new ApiFileResponse(img.MediaType, Content: Convert.FromBase64String(img.Base64));
    }
}
