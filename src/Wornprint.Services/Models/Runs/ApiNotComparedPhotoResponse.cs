namespace Wornprint.Services.Models.Runs;

/// <summary>A photo scanned in the run that never got a comparison, and why, so it doesn't silently vanish.</summary>
public sealed record ApiNotComparedPhotoResponse(int ImageId, string? ExternalKey, string Game, string Reason);
