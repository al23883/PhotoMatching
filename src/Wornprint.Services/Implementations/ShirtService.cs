using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Features;
using Wornprint.Services.Models.Shirts;
using Wornprint.Services.Models.ShirtImages;

namespace Wornprint.Services.Implementations;

public sealed class ShirtService(
    WornprintDbContext db,
    FileStore files,
    FingerprintService fingerprints,
    ICurrentUser currentUser) : IShirtService
{
    public async Task<List<ApiShirtSummaryResponse>> ListAsync()
    {
        var cid = await db.CurrentCompanyIdAsync(currentUser.Id);
        return await db.Shirts.Where(s => s.CompanyId == cid).OrderByDescending(s => s.Id).Select(ShirtMapper.ToSummary).ToListAsync();
    }

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiShirtRequest request)
    {
        if (await db.CurrentCompanyIdAsync(currentUser.Id) is not int cid) return ServiceError.NoCompany();
        var shirt = new Shirt().Apply(request);
        shirt.OwnerId = currentUser.Id;
        shirt.CompanyId = cid;
        db.Shirts.Add(shirt);
        await db.SaveChangesAsync();
        return new ApiIdResponse(shirt.Id);
    }

    public async Task<ServiceResult<ApiShirtDetailResponse>> GetAsync(int id)
    {
        var uid = currentUser.Id;
        var s = await db.Shirts.Include(x => x.Images).Include(x => x.Features).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId));
        if (s is null) return ServiceError.NotFound();
        return s.ToDetail();
    }

    public async Task<ServiceResult<ApiShirtPhotoCheckResponse>> CheckPhotosAsync(int id)
    {
        var uid = currentUser.Id;
        var s = await db.Shirts.Include(x => x.Images).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId));
        if (s is null) return ServiceError.NotFound();

        // Each photo is decoded and measured on a small copy: well under a second each, done off the request thread.
        var photos = new List<ApiShirtPhotoCheckItemResponse>();
        foreach (var i in s.Images.OrderBy(i => i.View).ThenBy(i => i.Id))
        {
            var bytes = await files.ReadAsync(i.FileId);
            try
            {
                if (bytes is null) throw new InvalidOperationException("The photo is missing.");
                var c = await Task.Run(() => PhotoQuality.Check(bytes));
                photos.Add(new ApiShirtPhotoCheckItemResponse(i.Id, i.View, c.LongEdge, c.Sharpness, c.Brightness, [.. c.Problems]));
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                photos.Add(new ApiShirtPhotoCheckItemResponse(i.Id, i.View, 0, 0, 0, ["This photo couldn't be read. Try uploading it again."]));
            }
        }
        return new ApiShirtPhotoCheckResponse(photos, [.. PhotoQuality.MissingViews(s.Images.Select(i => i.View))]);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ApiShirtRequest request)
    {
        var s = await FindAsync(id);
        if (s is null) return ServiceError.NotFound();
        s.Apply(request);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var s = await FindAsync(id);
        if (s is null) return ServiceError.NotFound();
        await db.DeleteRunsAsync(db.Runs.Where(r => r.ShirtId == id));
        // The shirt's photos and documents (stored files filed under it) are deleted with it.
        db.Shirts.Remove(s);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<List<int>>> UploadImagesAsync(int id, ApiUploadShirtImagesRequest request)
    {
        var uid = currentUser.Id;
        var companyId = await db.Shirts.Where(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId)).Select(x => (int?)x.CompanyId).FirstOrDefaultAsync();
        if (companyId is null) return ServiceError.NotFound();
        if (!Enum.TryParse<ShirtView>(request.View, out var view))
            return ServiceError.BadRequest("view is required (Front, Back, Left, Right, Collar, ClubBadge, ManufacturerLogo, Sponsor, LeftSleeve, RightSleeve).");
        if (request.Files.FirstOrDefault(f => !ImageLoader.IsSupported(f.FileName)) is { } bad)
            return ServiceError.BadRequest($"{bad.FileName}: unsupported file type.");
        var added = new List<int>();
        foreach (var file in request.Files)
        {
            byte[] bytes;
            await using (var s = file.OpenReadStream()) bytes = await FileStore.ReadAllAsync(s);
            // Stored under the shirt and its company, and the person who uploaded it.
            var stored = files.Add(bytes, file.FileName, ImageLoader.MediaTypeFor(file.FileName), StoredFileKind.ShirtPhoto,
                companyId, shirtId: id, ownerId: uid);
            var img = new ShirtImage { ShirtId = id, File = stored, OriginalFileName = file.FileName, View = view, Notes = request.Notes };
            db.ShirtImages.Add(img);
            await db.SaveChangesAsync();
            added.Add(img.Id);
        }
        return added;
    }

    public async Task<ServiceResult> BuildFingerprintAsync(int id, CancellationToken ct)
    {
        if (!await IsMineAsync(id)) return ServiceError.NotFound();
        try
        {
            await fingerprints.BuildAsync(id, ct);
            return ServiceResult.Success();
        }
        catch (Exception ex) when (ex is InvalidOperationException or VisionRefusedException or Anthropic.Exceptions.AnthropicException)
        {
            return ServiceError.Problem(ex.Message);
        }
    }

    public async Task<ServiceResult<ApiFeatureResponse>> AddFeatureAsync(int id, ApiFeatureRequest request)
    {
        if (!await IsMineAsync(id)) return ServiceError.NotFound();
        var f = new ShirtFeature { ShirtId = id, CreatedByUser = true }.Apply(request);
        db.ShirtFeatures.Add(f);
        await db.SaveChangesAsync();
        return f.ToResponse();
    }

    /// <summary>The shirt, if it belongs to one of the user's companies.</summary>
    private Task<Shirt?> FindAsync(int id)
    {
        var uid = currentUser.Id;
        return db.Shirts.FirstOrDefaultAsync(x => x.Id == id && db.MyCompanyIds(uid).Contains(x.CompanyId));
    }

    private Task<bool> IsMineAsync(int id)
    {
        var uid = currentUser.Id;
        return db.Shirts.AnyAsync(s => s.Id == id && db.MyCompanyIds(uid).Contains(s.CompanyId));
    }
}
