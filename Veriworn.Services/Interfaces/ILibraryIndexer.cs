using Veriworn.Services.Investigations;

namespace Veriworn.Services.Interfaces;

/// <summary>Brings a photo library's records in step with its source, copying new and changed photos into the database.</summary>
public interface ILibraryIndexer
{
    Task<IndexSummary> IndexAsync(int libraryId, CancellationToken ct);
}
