using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Shirts;

/// <summary>One reference photo's size, sharpness and brightness, and any problems found (empty = fine).</summary>
public sealed record ApiShirtPhotoCheckItemResponse(int ImageId, ShirtView View, int LongEdge, double Sharpness, double Brightness, List<string> Problems);
