using Wornprint.Core.Domain;

namespace Wornprint.Data.Services;

/// <summary>A stored file's details and its bytes.</summary>
public sealed record StoredFileData(StoredFile Info, byte[] Data);
