using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Storage;

namespace Veriworn.Tests;

/// <summary>A file store holding one file, id 1.</summary>
public sealed class FakeFileStore(byte[] data) : IFileStore
{
    public byte[]? Read(int id) => id == 1 ? data : null;

    public Task<byte[]?> ReadAsync(int id, CancellationToken ct = default) => Task.FromResult(Read(id));

    public StoredFile Add(byte[] data, string fileName, string contentType, StoredFileKind kind, int? companyId,
        int? shirtId = null, int? libraryId = null, string? ownerId = null, string? description = null) => throw new NotSupportedException();

    public Task<StoredFile> SaveAsync(byte[] data, string fileName, string contentType, StoredFileKind kind, int? companyId,
        int? shirtId = null, int? libraryId = null, string? ownerId = null, string? description = null, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<StoredFile?> InfoAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<StoredFileData?> GetAsync(int id, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<List<StoredFile>> ListForShirtAsync(int shirtId, StoredFileKind kind, CancellationToken ct = default) => throw new NotSupportedException();

    public Task DeleteAsync(IEnumerable<int?> ids, CancellationToken ct = default) => throw new NotSupportedException();

    public Task DeleteAsync(params int?[] ids) => throw new NotSupportedException();
}
