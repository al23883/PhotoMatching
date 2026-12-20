namespace Veriworn.Services.Imaging;

/// <summary>
/// A close-up the model asked for with the zoom tool, numbered in the order it was shown: its view name ("zoom-1"),
/// the photo it was cut from (the zoom name, e.g. "match" or "ref2") and the box it covers on that photo, in thousandths.
/// A box the model gives "in" this view is mapped back onto the photo with <see cref="Boxes.ToPhoto"/>.
/// </summary>
/// <param name="Size">The close-up's size in pixels, as shown.</param>
public sealed record ZoomView(string Name, string Image, int[] Box, (int Width, int Height)? Size = null);
