using Microsoft.AspNetCore.Http;

namespace Veriworn.Services.Models.Files;

/// <summary>Documents uploaded for a shirt (provenance letters, signed statements, auction records...).</summary>
public sealed record ApiUploadShirtDocumentsRequest(string? Description, IReadOnlyList<IFormFile> Files);
