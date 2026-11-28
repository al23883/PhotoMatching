using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Models.Libraries;

/// <summary>Step 2 of a folder upload: a batch of photos, each with its relative path (Paths[i] belongs to Files[i]).</summary>
public sealed record ApiLibraryFilesRequest(IReadOnlyList<IFormFile> Files, IReadOnlyList<string?> Paths);
