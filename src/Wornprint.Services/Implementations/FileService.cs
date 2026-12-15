using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Storage;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Files;

namespace Wornprint.Services.Implementations;

public sealed class FileService(WornprintDbContext db, FileStore files, ICurrentUser currentUser) : IFileService
{
    private const long MaxDocument = 25 * 1024 * 1024;

    public async Task<ServiceResult<ApiFileResponse>> GetAsync(int id, bool download = false)
    {
        var info = await files.InfoAsync(id);
        if (info is null || !await CanSeeAsync(info)) return ServiceError.NotFound();
        return await SendAsync(info, noCache: false, download);
    }

    public async Task<ServiceResult<ApiFileResponse>> SendAsync(int? id, bool noCache = false)
    {
        if (id is not int fileId || await files.InfoAsync(fileId) is not { } info) return ServiceError.NotFound();
        return await SendAsync(info, noCache, download: false);
    }

    private async Task<ServiceResult<ApiFileResponse>> SendAsync(StoredFile info, bool noCache, bool download)
    {
        var data = await files.ReadAsync(info.Id);
        if (data is not { Length: > 0 }) return ServiceError.NotFound();
        // A stored file never changes, so its hash is a safe ETag: unchanged files come back as 304.
        return new ApiFileResponse(info.ContentType, data)
        {
            NoCache = noCache,
            ETag = info.Sha256,
            DownloadName = download ? info.FileName : null,
        };
    }

    public async Task<ServiceResult<List<ApiStoredFileResponse>>> ListShirtDocumentsAsync(int shirtId)
    {
        if (await ShirtCompanyAsync(shirtId) is null) return ServiceError.NotFound();
        return await ListAsync(shirtId);
    }

    public async Task<ServiceResult<List<ApiStoredFileResponse>>> UploadShirtDocumentsAsync(int shirtId, ApiUploadShirtDocumentsRequest request)
    {
        if (await ShirtCompanyAsync(shirtId) is not int companyId) return ServiceError.NotFound();
        if (request.Files.Count == 0) return ServiceError.BadRequest("Choose at least one document to upload.");
        foreach (var f in request.Files)
        {
            if (!ContentTypes.IsDocument(f.FileName))
                return ServiceError.BadRequest($"{f.FileName}: use a PDF, an image (JPEG, PNG, WebP), a Word document or a text file.");
            if (f.Length == 0) return ServiceError.BadRequest($"{f.FileName} is empty.");
            if (f.Length > MaxDocument) return ServiceError.BadRequest($"{f.FileName} is too large. Please keep documents under 25 MB.");
        }
        foreach (var f in request.Files)
        {
            await using var s = f.OpenReadStream();
            // Tied to the shirt and its company as well as the person who uploaded it.
            files.Add(await FileStore.ReadAllAsync(s), f.FileName, ContentTypes.For(f.FileName), StoredFileKind.ShirtDocument,
                companyId, shirtId: shirtId, ownerId: currentUser.Id, description: Text.Clean(request.Description, 500));
        }
        await db.SaveChangesAsync();
        return await ListAsync(shirtId);
    }

    public async Task<ServiceResult> UpdateShirtDocumentAsync(int shirtId, int fileId, ApiUpdateDocumentRequest request)
    {
        if (await ShirtCompanyAsync(shirtId) is null) return ServiceError.NotFound();
        var doc = await db.StoredFiles.FirstOrDefaultAsync(f => f.Id == fileId && f.ShirtId == shirtId && f.Kind == StoredFileKind.ShirtDocument);
        if (doc is null) return ServiceError.NotFound();
        doc.Description = Text.Clean(request.Description, 500);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteShirtDocumentAsync(int shirtId, int fileId)
    {
        if (await ShirtCompanyAsync(shirtId) is null) return ServiceError.NotFound();
        if (!await db.StoredFiles.AnyAsync(f => f.Id == fileId && f.ShirtId == shirtId && f.Kind == StoredFileKind.ShirtDocument))
            return ServiceError.NotFound();
        await files.DeleteAsync(fileId);
        return ServiceResult.Success();
    }

    private async Task<List<ApiStoredFileResponse>> ListAsync(int shirtId)
    {
        var docs = await files.ListForShirtAsync(shirtId, StoredFileKind.ShirtDocument);
        var ownerIds = docs.Select(d => d.OwnerId).OfType<string>().Distinct().ToList();
        var names = await db.Users.Where(u => ownerIds.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.DisplayName ?? u.Email }).ToDictionaryAsync(u => u.Id, u => u.Name);
        return docs.Select(d => new ApiStoredFileResponse(d.Id, d.FileName, d.ContentType, d.Length, d.Description, d.CreatedUtc,
            d.OwnerId is not null && names.TryGetValue(d.OwnerId, out var n) ? n : null, $"/api/files/{d.Id}")).ToList();
    }

    /// <summary>The shirt's company, if the signed-in user is a member of it.</summary>
    private async Task<int?> ShirtCompanyAsync(int shirtId)
    {
        var uid = currentUser.Id;
        return await db.Shirts.Where(s => s.Id == shirtId && db.MyCompanyIds(uid).Contains(s.CompanyId))
            .Select(s => (int?)s.CompanyId).FirstOrDefaultAsync();
    }

    private async Task<bool> CanSeeAsync(StoredFile f) =>
        f.CompanyId is int cid ? await db.IsMemberAsync(currentUser.Id, cid) : f.OwnerId is not null && f.OwnerId == currentUser.Id;
}
