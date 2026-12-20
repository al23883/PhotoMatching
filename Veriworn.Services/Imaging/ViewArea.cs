namespace Veriworn.Services.Imaging;

/// <summary>One picture the model was shown: the photo it comes from (by zoom name) and the part of it, in thousandths.</summary>
/// <param name="Size">The picture's size in pixels as shown, to read a box given in pixels. Null when not known.</param>
public sealed record ViewArea(string Image, int[] Area, (int Width, int Height)? Size = null);
