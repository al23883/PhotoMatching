using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Models.ShirtImages;

/// <summary>Reference photos uploaded for one view of a shirt. View is the ShirtView name as sent by the browser.</summary>
public sealed record ApiUploadShirtImagesRequest(string? View, string? Notes, IReadOnlyList<IFormFile> Files);
