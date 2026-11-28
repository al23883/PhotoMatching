namespace Wornprint.Services.Models.Libraries;

/// <summary>Step 1 of a folder upload: create an empty managed library.</summary>
public sealed record ApiStartUploadRequest(string? Name);
