using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Storage;

/// <summary>
/// The one place files are kept and fetched: every photo, document, logo and signature is a <see cref="StoredFile"/>
/// row with its bytes in <see cref="StoredFileContent"/>. Nothing else reads or writes those tables, and nothing is
/// kept on disk. A file never changes once stored: an edited photo is stored as a new file, so a file's id (and its
/// SHA-256, used as the ETag) always means the same bytes.
/// </summary>
public class FileStore(VeriwornDbContext db) : IFileStore
{
    /// <summary>
    /// Adds a file to the context; it is written by the caller's next SaveChanges, together with whatever points at it.
    /// Files a company works on (shirt photos and documents, match photos, logos) must carry the company's id.
    /// </summary>
    public StoredFile Add(byte[] data, string fileName, string contentType, StoredFileKind kind, int? companyId,
        int? shirtId = null, int? libraryId = null, string? ownerId = null, string? description = null)
    {
        if (companyId is null && kind is not StoredFileKind.UserSignature)
            throw new ArgumentException($"A {kind} file must belong to a company.", nameof(companyId));
        var file = new StoredFile
        {
            Kind = kind,
            CompanyId = companyId,
            ShirtId = shirtId,
            LibraryId = libraryId,
            OwnerId = ownerId,
            FileName = Trim(Path.GetFileName(fileName.Replace('\\', '/').Split('/').Last()) is { Length: > 0 } n ? n : "file", 400),
            ContentType = contentType,
            Length = data.LongLength,
            Sha256 = Sha256Of(data),
            Description = string.IsNullOrWhiteSpace(description) ? null : Trim(description.Trim(), 500),
            Content = new StoredFileContent { Data = data },
        };
        db.StoredFiles.Add(file);
        return file;
    }

    /// <summary><see cref="Add"/> and save straight away.</summary>
    public async Task<StoredFile> SaveAsync(byte[] data, string fileName, string contentType, StoredFileKind kind, int? companyId,
        int? shirtId = null, int? libraryId = null, string? ownerId = null, string? description = null, CancellationToken ct = default)
    {
        var file = Add(data, fileName, contentType, kind, companyId, shirtId, libraryId, ownerId, description);
        await db.SaveChangesAsync(ct);
        return file;
    }

    /// <summary>Reads a whole stream (an upload) into memory, ready for <see cref="Add"/>.</summary>
    public static async Task<byte[]> ReadAllAsync(Stream stream, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        return ms.ToArray();
    }

    /// <summary>A file's details, without its bytes.</summary>
    public Task<StoredFile?> InfoAsync(int id, CancellationToken ct = default) =>
        db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);

    /// <summary>A file's details and bytes, or null if there is no such file.</summary>
    public async Task<StoredFileData?> GetAsync(int id, CancellationToken ct = default)
    {
        var info = await InfoAsync(id, ct);
        if (info is null) return null;
        var data = await ReadAsync(id, ct);
        return data is null ? null : new StoredFileData(info, data);
    }

    public Task<byte[]?> ReadAsync(int id, CancellationToken ct = default) =>
        db.StoredFileContents.AsNoTracking().Where(c => c.FileId == id).Select(c => c.Data).FirstOrDefaultAsync(ct);

    /// <summary>Synchronous read, for the image pipeline (see <see cref="DbFileContentReader"/>).</summary>
    public byte[]? Read(int id) =>
        db.StoredFileContents.AsNoTracking().Where(c => c.FileId == id).Select(c => c.Data).FirstOrDefault();

    /// <summary>A shirt's files of one kind (its documents, say), newest first, without their bytes.</summary>
    public Task<List<StoredFile>> ListForShirtAsync(int shirtId, StoredFileKind kind, CancellationToken ct = default) =>
        db.StoredFiles.AsNoTracking().Where(f => f.ShirtId == shirtId && f.Kind == kind)
            .OrderByDescending(f => f.CreatedUtc).ThenByDescending(f => f.Id).ToListAsync(ct);

    /// <summary>Deletes files (and their bytes). Rows that point at them must be gone or repointed first.</summary>
    public async Task DeleteAsync(IEnumerable<int?> ids, CancellationToken ct = default)
    {
        var list = ids.OfType<int>().Distinct().ToList();
        if (list.Count == 0) return;
        await db.StoredFiles.Where(f => list.Contains(f.Id)).ExecuteDeleteAsync(ct);
    }

    public Task DeleteAsync(params int?[] ids) => DeleteAsync(ids.AsEnumerable());

    public static string Sha256Of(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    private static string Trim(string s, int max) => s.Length <= max ? s : s[..max];
}
