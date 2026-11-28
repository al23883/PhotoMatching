using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Models.Profile;

/// <summary>A new signature: an uploaded image (optionally with its paper background removed) or one drawn on the page (Drawn: a PNG data URL).</summary>
public sealed record ApiAddSignatureRequest(
    string? Drawn,
    IFormFile? File,
    bool RemoveBackground,
    bool IsDefault,
    string? Label,
    string? SignerName,
    string? SignerRole);
