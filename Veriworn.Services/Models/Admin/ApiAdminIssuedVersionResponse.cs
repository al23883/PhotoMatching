namespace Veriworn.Services.Models.Admin;

/// <summary>
/// One version of an issued report: when it was issued, who was signed in and the name it was signed with. Result is as
/// printed ("Grade 9 · Signature: Authentic"), or null when the shirt has since been deleted.
/// </summary>
public sealed record ApiAdminIssuedVersionResponse(int Version, DateTime IssuedUtc, string? IssuedBy, string SignerName, string? Result);
