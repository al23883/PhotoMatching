using Microsoft.AspNetCore.Http;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Models.Features;
using Veriworn.Services.Models.ShirtImages;
using Veriworn.Services.Models.Shirts;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Services;

public sealed class ShirtService(
    VeriwornDbContext db,
    IFileStore files,
    IFingerprintService fingerprints,
    ICurrentUser currentUser, ICurrentCompany currentCompany) : IShirtService
{
    public async Task<List<ApiShirtSummaryResponse>> ListAsync()
    {
        var cid = currentCompany.Id;
        var shirts = await db.Shirts.Where(s => s.CompanyId == cid).OrderByDescending(s => s.Id).Select(ShirtMapper.ToSummary).ToListAsync();
        var progress = await ProgressAsync(cid);
        var issued = (await LatestIssues(db.ShirtReports.Where(r => r.Shirt!.CompanyId == cid)).ToListAsync()).ToDictionary(i => i.ShirtId);
        return [.. shirts.Select(s =>
        {
            var report = issued.GetValueOrDefault(s.Id);
            s = s with { IssuedHeadline = report?.Headline, IssuedReference = report?.Reference };
            return progress.TryGetValue(s.Id, out var p) ? s with { Progress = p, NextStep = ShirtProgressRules.NextStep(p) } : s;
        })];
    }

    /// <summary>What each of these reports says as last issued.</summary>
    private static IQueryable<IssuedSummary> LatestIssues(IQueryable<ShirtReport> reports) =>
        reports.Where(r => r.Issue > 0).Select(r => new IssuedSummary(r.ShirtId, r.Reference, r.Issues.Where(i => i.Issue == r.Issue).Select(i => i.Headline).FirstOrDefault()));

    /// <summary>How far each of the company's shirts has got. A few small queries for the whole list, never one per shirt.</summary>
    private async Task<Dictionary<int, ShirtProgress>> ProgressAsync(int? cid)
    {
        var shirts = await db.Shirts.AsNoTracking().Where(s => s.CompanyId == cid).ToListAsync();
        var withPhotos = (await db.ShirtImages.Where(i => i.Shirt!.CompanyId == cid).Select(i => i.ShirtId).Distinct().ToListAsync()).ToHashSet();
        var latestRuns = (await db.Runs.Where(r => r.Shirt!.CompanyId == cid).Select(r => new { r.Id, r.ShirtId, r.Status }).ToListAsync())
            .GroupBy(r => r.ShirtId).ToDictionary(g => g.Key, g => g.MaxBy(r => r.Id)!);
        var confirmedRuns = (await db.Comparisons.Where(c => c.Review == ReviewStatus.Confirmed && c.Sighting!.Run!.Shirt!.CompanyId == cid)
            .Select(c => c.Sighting!.RunId).Distinct().ToListAsync()).ToHashSet();
        var gradings = await db.ShirtGradings.AsNoTracking().Where(g => g.Shirt!.CompanyId == cid).ToDictionaryAsync(g => g.ShirtId);
        var issued = (await db.ShirtReports.Where(r => r.Shirt!.CompanyId == cid).Select(r => r.ShirtId).ToListAsync()).ToHashSet();

        return shirts.ToDictionary(s => s.Id, s =>
        {
            var run = latestRuns.GetValueOrDefault(s.Id);
            var grading = gradings.GetValueOrDefault(s.Id);
            var answers = GradingService.Parse(grading?.AnswersJson);
            return ShirtProgressRules.Of(new ShirtProgressFacts(
                ShirtProgressRules.DetailsComplete(s), withPhotos.Contains(s.Id), run?.Status,
                answers.NoPhotoMatch || (run is not null && confirmedRuns.Contains(run.Id)), answers, grading?.Grade is not null, issued.Contains(s.Id)));
        });
    }

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiShirtRequest request)
    {
        if (currentCompany.Id is not int cid) return ServiceError.NoCompany();
        if (LookFor.IsMissing(request.Notes)) return ServiceError.BadRequest(LookFor.Required);
        var shirt = new Shirt().Apply(request);
        shirt.OwnerId = currentUser.Id;
        shirt.CompanyId = cid;
        db.Shirts.Add(shirt);
        await db.SaveChangesAsync();
        return new ApiIdResponse(shirt.Id);
    }

    public async Task<ServiceResult<ApiShirtDetailResponse>> GetAsync(int id)
    {
        var s = await db.Shirts.Include(x => x.Images).Include(x => x.Features).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == currentCompany.Id);
        if (s is null) return ServiceError.NotFound();
        var issued = await LatestIssues(db.ShirtReports.Where(r => r.ShirtId == id)).FirstOrDefaultAsync();
        return s.ToDetail() with { IssuedHeadline = issued?.Headline, IssuedReference = issued?.Reference };
    }

    public async Task<ServiceResult<ApiShirtPhotoCheckResponse>> CheckPhotosAsync(int id)
    {
        var s = await db.Shirts.Include(x => x.Images).AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == currentCompany.Id);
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
        if (LookFor.IsMissing(request.Notes)) return ServiceError.BadRequest(LookFor.Required);
        s.Apply(request);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateCustomerAsync(int id, ApiShirtCustomer customer)
    {
        var s = await FindAsync(id);
        if (s is null) return ServiceError.NotFound();
        if (new[] { customer.FirstName, customer.Surname, customer.Email, customer.Phone, customer.Address }.Any(string.IsNullOrWhiteSpace))
            return ServiceError.BadRequest("Fill in all of the customer's details.");
        if (!MailAddress.TryCreate(customer.Email!.Trim(), out _))
            return ServiceError.BadRequest("Enter a valid email address.");
        s.Apply(customer);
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
        var shirt = await db.Shirts.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == currentCompany.Id);
        if (shirt is null) return ServiceError.NotFound();
        if (!Enum.TryParse<ShirtView>(request.View, out var view))
            return ServiceError.BadRequest("view is required (Front, Back, Left, Right, Collar, ClubBadge, ManufacturerLogo, Sponsor, LeftSleeve, RightSleeve).");
        if (request.Files.FirstOrDefault(f => !ImageLoader.IsSupported(f.FileName)) is { } bad)
            return ServiceError.BadRequest($"{bad.FileName}: unsupported file type.");
        if (request.Files.FirstOrDefault(f => f.Length > ImageLoader.MaxFileBytes) is { } big) return ServiceError.BadRequest(ImageLoader.TooBig(big.FileName));
        // Every photo is checked before any is kept: a name ending in .jpg doesn't make a file a photo.
        var photos = new List<(IFormFile File, byte[] Bytes)>();
        foreach (var file in request.Files)
        {
            await using var s = file.OpenReadStream();
            var bytes = await FileStore.ReadAllAsync(s);
            if (!ImageLoader.IsPhoto(bytes)) return ServiceError.BadRequest($"{file.FileName} isn't a photo we can read.");
            photos.Add((file, bytes));
        }
        var added = new List<int>();
        foreach (var (file, bytes) in photos)
        {
            // Stored under the shirt and its company, and the person who uploaded it.
            var stored = files.Add(bytes, file.FileName, ImageLoader.MediaTypeOf(bytes), StoredFileKind.ShirtPhoto,
                shirt.CompanyId, shirtId: id, ownerId: uid);
            var img = new ShirtImage { ShirtId = id, File = stored, OriginalFileName = file.FileName, View = view, Notes = request.Notes };
            db.ShirtImages.Add(img);
            shirt.PhotosChangedUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
            added.Add(img.Id);
        }
        return added;
    }

    public async Task<ServiceResult> BuildFingerprintAsync(int id, CancellationToken ct)
    {
        if (!await IsMineAsync(id)) return ServiceError.NotFound();
        if (LookFor.IsMissing(await db.Shirts.Where(s => s.Id == id).Select(s => s.Notes).FirstAsync(ct)))
            return ServiceError.BadRequest(LookFor.Required);
        try
        {
            await fingerprints.BuildAsync(id, ct);
            return ServiceResult.Success();
        }
        catch (Exception ex) when (ex is InvalidOperationException or VisionRefusedException or VisionRequestException)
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
        return db.Shirts.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == currentCompany.Id);
    }

    private Task<bool> IsMineAsync(int id)
    {
        return db.Shirts.AnyAsync(s => s.Id == id && s.CompanyId == currentCompany.Id);
    }
}
