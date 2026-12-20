using Veriworn.Core.Enum;
using Veriworn.Core.Models;

namespace Veriworn.Services.Matching;

/// <summary>
/// A match photo is compared only with the side of the shirt picked for it: front with front, back with back, a side with
/// the same side. Nothing is guessed: a photo with no view picked is compared with the whole shirt.
/// </summary>
public static class CompareSides
{
    /// <summary>The side a photo shows, from the view picked for it. The same for match photos and photos of the shirt.</summary>
    public static CompareSide Of(ShirtView? view) => view switch
    {
        ShirtView.Front or ShirtView.Collar or ShirtView.ClubBadge or ShirtView.ManufacturerLogo or ShirtView.Sponsor => CompareSide.Front,
        ShirtView.Back => CompareSide.Back,
        ShirtView.Left or ShirtView.LeftSleeve => CompareSide.Left,
        ShirtView.Right or ShirtView.RightSleeve => CompareSide.Right,
        ShirtView.Sleeve => CompareSide.Left | CompareSide.Right,   // older photos: which sleeve isn't known
        _ => CompareSide.All,
    };

    /// <summary>
    /// The side a feature is on: that of the photo it was found in. Without one (added by hand, say) it goes by the views
    /// it can be checked from.
    /// </summary>
    public static CompareSide Of(ShirtFeature feature, IEnumerable<ShirtImage> images)
    {
        if (images.FirstOrDefault(i => i.Id == feature.RefImageId) is { } image) return Of(image.View);
        var sides = feature.BestViews.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(v => Enum.TryParse<ShirtView>(v, out var view) && view != ShirtView.Detail ? Of(view) : CompareSide.None)
            .Aggregate(CompareSide.None, (a, b) => a | b);
        return sides == CompareSide.None ? CompareSide.All : sides;
    }

    public static bool CanCompare(CompareSide a, CompareSide b) => (a & b) != CompareSide.None;

    /// <summary>How a side is named to people: "front", "left side"...</summary>
    public static string Label(CompareSide side) => side switch
    {
        CompareSide.Front => "front",
        CompareSide.Back => "back",
        CompareSide.Left => "left side",
        CompareSide.Right => "right side",
        CompareSide.Left | CompareSide.Right => "sides",
        _ => "whole shirt",
    };
}
