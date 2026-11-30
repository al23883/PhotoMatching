namespace Wornprint.Services.Models.Shirts;

/// <summary>What could be better about a shirt's reference photos, before (or after) they are studied.</summary>
public sealed record ApiShirtPhotoCheckResponse(List<ApiShirtPhotoCheckItemResponse> Photos, List<string> MissingViews);
