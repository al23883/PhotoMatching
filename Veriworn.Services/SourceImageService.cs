using Microsoft.EntityFrameworkCore;
using Veriworn.Data;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.SourceImages;
using Veriworn.Services.Storage;

namespace Veriworn.Services;

public sealed class SourceImageService(VeriwornDbContext db, ImageLoader images, IFileService files, ICurrentCompany currentCompany) : ISourceImageService
{
    public async Task<ServiceResult<ApiFileResponse>> GetFileAsync(int id)
    {
        var img = await db.SourceImages.Include(i => i.Library).FirstOrDefaultAsync(i => i.Id == id);
        if (img is null || img.Library!.CompanyId != currentCompany.Id) return ServiceError.NotFound();
        return await files.SendAsync(img.FileId);
    }

    public async Task<ServiceResult> SetViewAsync(int id, ApiSetSourceImageViewRequest request)
    {
        if (request.View is { } view && !Enum.IsDefined(view)) return ServiceError.BadRequest("Choose a view from the list.");
        var img = await db.SourceImages.FirstOrDefaultAsync(i => i.Id == id && i.Library!.CompanyId == currentCompany.Id);
        if (img is null) return ServiceError.NotFound();
        img.View = request.View;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiFileResponse>> CropAsync(ApiCropRequest request)
    {
        var id = request.Id;
        var fileId = request.Kind switch
        {
            "source" => await db.SourceImages.Where(i => i.Id == id && i.Library!.CompanyId == currentCompany.Id).Select(i => i.FileId).FirstOrDefaultAsync(),
            "shirt" => await db.ShirtImages.Where(i => i.Id == id && i.Shirt!.CompanyId == currentCompany.Id).Select(i => (int?)i.FileId).FirstOrDefaultAsync(),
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
        catch (Exception ex) when (ex is StoredFileMissingException or InvalidOperationException) { return ServiceError.NotFound(); }
        return new ApiFileResponse(img.MediaType, Content: Convert.FromBase64String(img.Base64));
    }
}
