namespace Wornprint.Services.Models.Runs;

/// <summary>A landmark area (logo, crest, sponsor). Box: x,y,w,h in thousandths.</summary>
public sealed record ApiLandmarkRegionResponse(string Key, string Label, string Box);
