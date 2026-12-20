using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Storage;

namespace Veriworn.Services.Interfaces;

/// <summary>The one place files (photos, documents, logos, signatures) are kept and fetched.</summary>
public interface IFileStore
{
    /// <summary>Adds a file to the context; it is written by the caller's next SaveChanges, together with whatever points at it.</summary>
    StoredFile Add(byte[] data, string fileName, string contentType, StoredFileKind kind, int? companyId,
        int? shirtId = null, int? libraryId = null, string? ownerId = null, string? description = null);

    /// <summary><see cref="Add"/> and save straight away.</summary>
    Task<StoredFile> SaveAsync(byte[] data, string fileName, string contentType, StoredFileKind kind, int? companyId,
        int? shirtId = null, int? libraryId = null, string? ownerId = null, string? description = null, CancellationToken ct = default);

    /// <summary>A file's details, without its bytes.</summary>
    Task<StoredFile?> InfoAsync(int id, CancellationToken ct = default);

    /// <summary>A file's details and bytes, or null if there is no such file.</summary>
    Task<StoredFileData?> GetAsync(int id, CancellationToken ct = default);

    Task<byte[]?> ReadAsync(int id, CancellationToken ct = default);

    /// <summary>Synchronous read, for the image pipeline.</summary>
    byte[]? Read(int id);

    /// <summary>A shirt's files of one kind, newest first, without their bytes.</summary>
    Task<List<StoredFile>> ListForShirtAsync(int shirtId, StoredFileKind kind, CancellationToken ct = default);

    /// <summary>Deletes files (and their bytes). Rows that point at them must be gone or repointed first.</summary>
    Task DeleteAsync(IEnumerable<int?> ids, CancellationToken ct = default);

    Task DeleteAsync(params int?[] ids);
}
