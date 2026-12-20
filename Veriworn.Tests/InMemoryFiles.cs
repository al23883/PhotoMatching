using Veriworn.Services.Interfaces;

namespace Veriworn.Tests;

/// <summary>Stored files for tests, by id, standing in for the database.</summary>
public sealed class InMemoryFiles : Dictionary<int, byte[]>, IFileContentReader
{
    public byte[]? Read(int fileId) => TryGetValue(fileId, out var data) ? data : null;
}
