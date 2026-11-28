using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Libraries;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Services.Implementations;

public sealed class LibraryService(
    WornprintDbContext db,
    LibraryIndexer indexer,
    StoragePaths paths,
    ICurrentUser currentUser) : ILibraryService
{
    public async Task<List<ApiLibrarySummaryResponse>> ListAsync()
    {
        var cid = await db.CurrentCompanyIdAsync(currentUser.Id);
        return await db.Libraries.Where(l => l.CompanyId == cid).OrderBy(l => l.Name).Select(LibraryMapper.ToSummary).ToListAsync();
    }

    public async Task<ServiceResult<ApiLibraryCreatedResponse>> CreateAsync(ApiCreateLibraryRequest request, CancellationToken ct)
    {
        if (request.Kind == LibraryKind.Folder && !Directory.Exists(Environment.ExpandEnvironmentVariables(request.Location)))
            return ServiceError.BadRequest($"Folder not found: {request.Location}");
        if (await db.CurrentCompanyIdAsync(currentUser.Id) is not int cid) return ServiceError.NoCompany();
        var lib = new ImageLibrary { Name = request.Name.Trim(), Kind = request.Kind, Location = request.Location.Trim(), OwnerId = currentUser.Id, CompanyId = cid };
        db.Libraries.Add(lib);
        await db.SaveChangesAsync(ct);
        var summary = request.Kind == LibraryKind.Folder ? (await indexer.IndexAsync(lib.Id, ct)).ToResponse() : null;
        return new ApiLibraryCreatedResponse(lib.Id, summary);
    }

    public async Task<ServiceResult<ApiLibraryUploadedResponse>> UploadAsync(ApiUploadLibraryRequest request, CancellationToken ct)
    {
        if (request.Files.Count == 0) return ServiceError.BadRequest("Add at least one photo.");
        if (request.Files.Any(f => !ImageLoader.IsSupported(f.FileName)))
            return ServiceError.BadRequest("Only image files (JPEG, PNG, WebP) are supported.");
        if (await db.CurrentCompanyIdAsync(currentUser.Id) is not int cid) return ServiceError.NoCompany();

        var lib = new ImageLibrary { Name = UploadName(request.Name), Kind = LibraryKind.Folder, Location = "", OwnerId = currentUser.Id, CompanyId = cid };
        db.Libraries.Add(lib);
        await db.SaveChangesAsync(ct);

        var folder = paths.LibraryFolder(lib.Id);
        lib.Location = folder;
        foreach (var file in request.Files)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            var path = Path.Combine(folder, $"{Guid.NewGuid():N}{ext}");
            await using var fs = File.Create(path);
            await file.CopyToAsync(fs, ct);
        }
        await db.SaveChangesAsync(ct);
        var summary = await indexer.IndexAsync(lib.Id, ct);
        return new ApiLibraryUploadedResponse(lib.Id, lib.Name, summary.ToResponse());
    }

    public async Task<ServiceResult<ApiLibraryStartedResponse>> StartUploadAsync(ApiStartUploadRequest request, CancellationToken ct)
    {
        if (await db.CurrentCompanyIdAsync(currentUser.Id) is not int cid) return ServiceError.NoCompany();
        var lib = new ImageLibrary { Name = UploadName(request.Name), Kind = LibraryKind.Folder, Location = "", OwnerId = currentUser.Id, CompanyId = cid };
        db.Libraries.Add(lib);
        await db.SaveChangesAsync(ct);
        lib.Location = paths.LibraryFolder(lib.Id);
        await db.SaveChangesAsync(ct);
        return new ApiLibraryStartedResponse(lib.Id, lib.Name);
    }

    public async Task<ServiceResult<ApiLibraryFilesSavedResponse>> AddFilesAsync(int id, ApiLibraryFilesRequest request, CancellationToken ct)
    {
        var uid = currentUser.Id;
        var lib = await db.Libraries.FirstOrDefaultAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId), ct);
        if (lib is null) return ServiceError.NotFound();
        if (!paths.IsManagedLibrary(lib.Location)) return ServiceError.BadRequest("Photos can only be added to an uploaded photo set.");
        var root = Path.GetFullPath(lib.Location);
        var saved = 0;
        for (var i = 0; i < request.Files.Count; i++)
        {
            var file = request.Files[i];
            if (!ImageLoader.IsSupported(file.FileName)) continue;
            var rel = SafePaths.RelativePath(i < request.Paths.Count ? request.Paths[i] : null, file.FileName);
            var target = Path.GetFullPath(Path.Combine(root, rel));
            if (!target.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            target = SafePaths.Unique(target);
            await using var fs = File.Create(target);
            await file.CopyToAsync(fs, ct);
            saved++;
        }
        return new ApiLibraryFilesSavedResponse(saved);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var uid = currentUser.Id;
        var lib = await db.Libraries.FirstOrDefaultAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId));
        if (lib is null) return ServiceError.NotFound();
        await db.DeleteRunsAsync(db.Runs.Where(r => r.LibraryId == id));
        db.Libraries.Remove(lib);
        await db.SaveChangesAsync();
        // Only delete files we own (uploaded sets); a user's own folder is never touched.
        if (paths.IsManagedLibrary(lib.Location) && Directory.Exists(lib.Location))
            try { Directory.Delete(lib.Location, recursive: true); } catch { /* best effort */ }
        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ApiIndexSummaryResponse>> IndexAsync(int id, CancellationToken ct)
    {
        if (!await IsMineAsync(id)) return ServiceError.NotFound();
        try { return (await indexer.IndexAsync(id, ct)).ToResponse(); }
        catch (Exception ex) when (ex is DirectoryNotFoundException or NotSupportedException) { return ServiceError.Problem(ex.Message); }
    }

    public async Task<ServiceResult<List<ApiSourceImageResponse>>> ListImagesAsync(int id)
    {
        if (!await IsMineAsync(id)) return ServiceError.NotFound();
        return await db.SourceImages.Where(i => i.LibraryId == id && !i.Missing).OrderBy(i => i.ExternalKey).Take(500)
            .Select(LibraryMapper.ToSourceImage).ToListAsync();
    }

    private Task<bool> IsMineAsync(int id)
    {
        var uid = currentUser.Id;
        return db.Libraries.AnyAsync(l => l.Id == id && db.MyCompanyIds(uid).Contains(l.CompanyId));
    }

    private static string UploadName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? $"Uploaded photos — {DateTime.Now:d MMM yyyy, HH:mm}" : name.Trim();
}
