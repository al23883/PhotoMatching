namespace Wornprint.Services.Models.ShirtImages;

/// <summary>How many feature boxes moved with the edit, how many were cut off, and how many landmarks survived (null if none were on this photo).</summary>
public sealed record ApiPhotoEditResponse(int Moved, int CutOff, int? LandmarksKept);
