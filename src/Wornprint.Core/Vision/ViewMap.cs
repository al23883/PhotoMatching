namespace Wornprint.Core.Vision;

/// <summary>
/// The pictures the model was shown in one request, by view name ("match", "closeup", "feature-#12", "ref1",
/// "zoom-3"), each with the photo it was cut from and where. The model gives a box in thousandths of the picture it
/// actually saw the feature in, plus that picture's name (boxIn); this maps it onto the whole photo. Asking it to do
/// that arithmetic itself (crop offset + box x crop size) is what put circles in the wrong place.
///
/// A box with no boxIn, or one naming a picture this request didn't show, is taken as a whole-photo box, as boxes
/// were before views existed, so saved answers and older responses still read the same.
/// </summary>
public sealed class ViewMap
{
    private static readonly int[] Whole = [0, 0, 1000, 1000];
    private readonly Dictionary<string, ViewArea> _views = new();

    /// <summary>Records a picture: <paramref name="area"/> of <paramref name="image"/> (null = the whole photo).</summary>
    public ViewMap Add(string name, string image, int[]? area = null)
    {
        _views[Key(name)] = new ViewArea(image, area ?? Whole);
        return this;
    }

    /// <summary>Records the zoom tool's close-ups.</summary>
    public ViewMap AddZooms(IEnumerable<ZoomView>? zooms)
    {
        foreach (var z in zooms ?? []) Add(z.Name, z.Image, z.Box);
        return this;
    }

    /// <summary>How a picture's name is shown to the model, in the text just before it.</summary>
    public static string Label(string name) => $"[view \"{name}\"]";

    /// <summary>The feature-close-up view name for a fingerprint feature number.</summary>
    public static string FeatureView(int featureId) => $"feature-#{featureId}";

    /// <summary>
    /// The box on the whole of the photo it belongs to, and that photo's name. Unknown or missing boxIn: the box as
    /// given, on <paramref name="defaultImage"/>. Null when there is no box, or it can't be mapped (out of range).
    /// </summary>
    public (string Image, List<int> Box)? Resolve(string? boxIn, IReadOnlyList<int>? box, string defaultImage)
    {
        if (box is not { Count: 4 }) return null;
        if (string.IsNullOrWhiteSpace(boxIn) || !_views.TryGetValue(Key(boxIn), out var view)) return (defaultImage, box.ToList());
        return Boxes.ToPhoto(box, view.Area) is { } mapped ? (view.Image, mapped) : null;
    }

    /// <summary>
    /// The box on <paramref name="image"/>, or null when there is none or it was given in a picture of another photo
    /// (a zoom into a reference photo can't mark a spot on the match photo).
    /// </summary>
    public List<int>? ResolveOn(string image, string? boxIn, IReadOnlyList<int>? box) =>
        Resolve(boxIn, box, image) is { } r && r.Image == image ? r.Box : null;

    // Forgiving about how the name is written back: only letters and digits count ("Feature #12" = "feature-#12",
    // "zoom 3" = "zoom-3"). No two view names differ only in punctuation.
    private static string Key(string name) => new(name.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray());
}
