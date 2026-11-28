using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Models.Libraries;

/// <summary>Match photos uploaded in one go as a new library.</summary>
public sealed record ApiUploadLibraryRequest(string? Name, IReadOnlyList<IFormFile> Files);
