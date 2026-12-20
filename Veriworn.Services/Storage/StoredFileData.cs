using Veriworn.Core.Models;

namespace Veriworn.Services.Storage;

/// <summary>A stored file's details and its bytes.</summary>
public sealed record StoredFileData(StoredFile Info, byte[] Data);
