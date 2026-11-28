using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;
using Wornprint.Core;

namespace Wornprint.Services.Infrastructure;

/// <summary>Resolves where uploaded reference photos are kept.</summary>
public class StoragePaths(IOptions<StorageOptions> options, IWebHostEnvironment env)
{
    public string Root => Path.GetFullPath(Path.Combine(env.ContentRootPath, options.Value.Root));
    public string ShirtFolder(int shirtId) => Directory.CreateDirectory(Path.Combine(Root, "shirts", shirtId.ToString())).FullName;
    /// <summary>Managed folder that holds match photos uploaded for a library (as opposed to a user's own folder).</summary>
    public string LibraryFolder(int libraryId) => Directory.CreateDirectory(Path.Combine(Root, "libraries", libraryId.ToString())).FullName;
    /// <summary>True when a library's location is a managed upload folder we own (and may delete).</summary>
    public bool IsManagedLibrary(string? location) =>
        !string.IsNullOrEmpty(location) && Path.GetFullPath(location).StartsWith(Path.Combine(Root, "libraries"), StringComparison.OrdinalIgnoreCase);
}
