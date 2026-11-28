namespace Wornprint.Services.Models.Profile;

public sealed record ApiUpdateSignatureRequest(string? Label, string? SignerName, string? SignerRole, bool IsDefault);
