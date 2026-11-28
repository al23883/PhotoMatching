namespace Wornprint.Services.Models.Profile;

public sealed record ApiProfileResponse(string? Email, string? DisplayName, bool UseDefaultSignature, List<ApiSignatureResponse> Signatures);
