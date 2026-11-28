namespace Wornprint.Services.Models.Profile;

public sealed record ApiSignatureResponse(int Id, string Label, string? SignerName, string? SignerRole, bool IsDefault, DateTime CreatedUtc);
