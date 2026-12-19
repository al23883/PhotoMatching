using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Models.Libraries;

/// <summary>Step 2 of a folder upload: a batch of photos, each with its relative path (Paths[i] belongs to Files[i])
/// and the view picked for it (a ShirtView name in Views[i], blank when none was picked).</summary>
public sealed record ApiLibraryFilesRequest(IReadOnlyList<IFormFile> Files, IReadOnlyList<string?> Paths, IReadOnlyList<string?> Views);
