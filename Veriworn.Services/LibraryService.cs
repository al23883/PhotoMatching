using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Models.Libraries;
using Veriworn.Services.Models.SourceImages;
using Veriworn.Services.Sources;
using Veriworn.Services.Storage;

namespace Veriworn.Services;

public sealed class LibraryService(
    VeriwornDbContext db,
    ILibraryIndexer indexer,
    IFileStore files,
    ICurrentUser currentUser, ICurrentCompany currentCompany) : ILibraryService
{
    public async Task<List<ApiLibrarySummaryResponse>> ListAsync()
    {
        var cid = currentCompany.Id;
        var list = await db.Libraries.Where(l => l.CompanyId == cid).OrderBy(l => l.Name).Select(LibraryMapper.ToSummary).ToListAsync();
        // Where a linked folder is on the server is only a site admin's business.
        return currentUser.IsSiteAdmin ? list : [.. list.Select(l => l with { Location = "" })];
    }

    public async Task<ServiceResult<ApiLibraryCreatedResponse>> CreateAsync(ApiCreateLibraryRequest request, CancellationToken ct)
    {
        if (request.Kind == LibraryKind.Uploaded) return ServiceError.BadRequest("Upload photos to make an uploaded photo set.");
        // A folder is read from the server's own disk, where another company's photos may be: only a site admin can point at one.
        if (request.Kind != LibraryKind.Uploaded && !currentUser.IsSiteAdmin) return ServiceError.Forbidden();
        if (request.Kind == LibraryKind.Folder && !Directory.Exists(Environment.ExpandEnvironmentVariables(request.Location)))
            return ServiceError.BadRequest($"Folder not found: {request.Location}");
        if (currentCompany.Id is not int cid) return ServiceError.NoCompany();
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
        if (request.Files.FirstOrDefault(f => f.Length > ImageLoader.MaxFileBytes) is { } big) return ServiceError.BadRequest(ImageLoader.TooBig(big.FileName));
        if (currentCompany.Id is not int cid) return ServiceError.NoCompany();

        var lib = new ImageLibrary { Name = UploadName(request.Name), Kind = LibraryKind.Uploaded, Location = "", OwnerId = currentUser.Id, CompanyId = cid };
        db.Libraries.Add(lib);
        await db.SaveChangesAsync(ct);
        await AddPhotosAsync(lib, request.Files.Select(f => (f, (string?)null, (ShirtView?)null)).ToList(), ct);
        var summary = await indexer.IndexAsync(lib.Id, ct);
        return new ApiLibraryUploadedResponse(lib.Id, lib.Name, summary.ToResponse());
    }

    public async Task<ServiceResult<ApiLibraryStartedResponse>> StartUploadAsync(ApiStartUploadRequest request, CancellationToken ct)
    {
        if (currentCompany.Id is not int cid) return ServiceError.NoCompany();
        var lib = new ImageLibrary { Name = UploadName(request.Name), Kind = LibraryKind.Uploaded, Location = "", OwnerId = currentUser.Id, CompanyId = cid };
        db.Libraries.Add(lib);
        await db.SaveChangesAsync(ct);
        return new ApiLibraryStartedResponse(lib.Id, lib.Name);
    }

    public async Task<ServiceResult<ApiLibraryFilesSavedResponse>> AddFilesAsync(int id, ApiLibraryFilesRequest request, CancellationToken ct)
    {
        var lib = await db.Libraries.FirstOrDefaultAsync(l => l.Id == id && l.CompanyId == currentCompany.Id, ct);
        if (lib is null) return ServiceError.NotFound();
        if (lib.Kind != LibraryKind.Uploaded) return ServiceError.BadRequest("Photos can only be added to an uploaded photo set.");
        var saved = await AddPhotosAsync(lib,
            request.Files.Select((f, i) => (f, i < request.Paths.Count ? request.Paths[i] : null,
                i < request.Views.Count && Enum.TryParse<ShirtView>(request.Views[i], out var view) && Enum.IsDefined(view) ? view : (ShirtView?)null)).ToList(), ct);
        return new ApiLibraryFilesSavedResponse(saved);
    }

    /// <summary>
    /// Stores uploaded match photos in the database, under the library and its company. Each photo keeps its path
    /// within the uploaded folder ("2024-05-19 Arsenal v Everton/photo.jpg"), and its folder names the game.
    /// </summary>
    private async Task<int> AddPhotosAsync(ImageLibrary lib, List<(IFormFile File, string? Path, ShirtView? View)> uploads, CancellationToken ct)
    {
        var keys = (await db.SourceImages.Where(i => i.LibraryId == lib.Id).Select(i => i.ExternalKey).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var saved = 0;
        foreach (var (file, path, view) in uploads)
        {
            if (!ImageLoader.IsSupported(file.FileName)) continue;
            if (file.Length > ImageLoader.MaxFileBytes) continue;
            byte[] bytes;
            await using (var s = file.OpenReadStream()) bytes = await FileStore.ReadAllAsync(s, ct);
            if (!ImageLoader.IsPhoto(bytes)) continue;   // only named like one, or too large to open safely
            var key = UniqueKey(SafePaths.RelativePath(path, file.FileName).Replace('\\', '/'), keys);
            var (eventName, eventDate) = FolderImageSourceProvider.EventFromRelativePath(key);
            db.SourceImages.Add(new SourceImage
            {
                LibraryId = lib.Id,
                ExternalKey = key,
                File = files.Add(bytes, key, ImageLoader.MediaTypeOf(bytes), StoredFileKind.LibraryPhoto, lib.CompanyId,
                    libraryId: lib.Id, ownerId: currentUser.Id),
                ContentHash = ImageLoader.Hash(bytes),
                PictureHash = ImageLoader.PictureHash(bytes),
                EventName = eventName,
                EventDate = eventDate,
                View = view,
            });
            saved++;
        }
        await db.SaveChangesAsync(ct);
        return saved;
    }

    /// <summary>photo.jpg, then photo (2).jpg, ... so every photo in a library has its own key.</summary>
    private static string UniqueKey(string key, HashSet<string> taken)
    {
        var candidate = key;
        for (var n = 2; !taken.Add(candidate); n++)
        {
            var dir = Path.GetDirectoryName(key)?.Replace('\\', '/');
            var name = $"{Path.GetFileNameWithoutExtension(key)} ({n}){Path.GetExtension(key)}";
            candidate = string.IsNullOrEmpty(dir) ? name : $"{dir}/{name}";
        }
        return candidate;
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var lib = await db.Libraries.FirstOrDefaultAsync(l => l.Id == id && l.CompanyId == currentCompany.Id);
        if (lib is null) return ServiceError.NotFound();
        await db.DeleteRunsAsync(db.Runs.Where(r => r.LibraryId == id));
        // The stored copies of its photos go with it; a linked folder on this computer is never touched.
        db.Libraries.Remove(lib);
        await db.SaveChangesAsync();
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
        return db.Libraries.AnyAsync(l => l.Id == id && l.CompanyId == currentCompany.Id);
    }

    private static string UploadName(string? name) =>
        string.IsNullOrWhiteSpace(name) ? $"Uploaded photos — {DateTime.Now:d MMM yyyy, HH:mm}" : name.Trim();
}
