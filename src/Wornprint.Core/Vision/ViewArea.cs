namespace Wornprint.Core.Vision;

/// <summary>One picture the model was shown: the photo it comes from (by zoom name) and the part of it, in thousandths.</summary>
public sealed record ViewArea(string Image, int[] Area);
