namespace Veriworn.Services.Storage;

/// <summary>A stored file the pipeline needed is not in the database (deleted, or never imported).</summary>
public class StoredFileMissingException(int fileId) : IOException($"Stored file {fileId} was not found.")
{
    public int FileId { get; } = fileId;
}
