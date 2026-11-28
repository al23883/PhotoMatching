namespace Wornprint.Services.Models.ShirtImages;

/// <summary>Crop and/or rotate a reference photo. X, Y, W, H are the crop in thousandths of the rotated photo.</summary>
public sealed record ApiPhotoEditRequest(int QuarterTurns, double X, double Y, double W, double H);
