using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Storage;

/// <summary>
/// Gives the image pipeline (a singleton) the bytes of stored files, through <see cref="IFileStore"/>. A run crops the
/// same reference photos many times, so recently read files are kept in memory (up to 512 MB). Stored files never
/// change, so a cached copy is never out of date.
/// </summary>
public sealed class DbFileContentReader(IServiceScopeFactory scopes) : IFileContentReader, IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = 512L * 1024 * 1024 });

    public byte[]? Read(int fileId)
    {
        if (_cache.TryGetValue(fileId, out byte[]? cached)) return cached;
        using var scope = scopes.CreateScope();
        var data = scope.ServiceProvider.GetRequiredService<IFileStore>().Read(fileId);
        if (data is not null)
            _cache.Set(fileId, data, new MemoryCacheEntryOptions { Size = Math.Max(1, data.LongLength), SlidingExpiration = TimeSpan.FromMinutes(30) });
        return data;
    }

    public void Dispose() => _cache.Dispose();
}
