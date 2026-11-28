namespace Wornprint.Services.Models.Runs;

/// <summary>The reference photo the shirt landmarks were found on, and their areas.</summary>
public sealed record ApiShirtLandmarksResponse(int ImageId, List<ApiLandmarkRegionResponse> Regions);
