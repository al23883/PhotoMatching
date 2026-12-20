using Veriworn.Core.Enum;

namespace Veriworn.Core.Helpers;

/// <summary>How each reference photo view is named in the app and described to the AI.</summary>
public static class ShirtViews
{
    public static readonly IReadOnlySet<ShirtView> CloseUps = new HashSet<ShirtView>
    {
        ShirtView.Detail, ShirtView.Collar, ShirtView.ClubBadge, ShirtView.ManufacturerLogo, ShirtView.Sponsor,
        ShirtView.Sleeve, ShirtView.LeftSleeve, ShirtView.RightSleeve,
    };

    public static string Describe(ShirtView v) => v switch
    {
        ShirtView.Front => "the whole front of the shirt",
        ShirtView.Back => "the whole back of the shirt (name and number)",
        ShirtView.Left => "the left side of the shirt (as worn)",
        ShirtView.Right => "the right side of the shirt (as worn)",
        ShirtView.Collar => "a close-up of the collar and neckline",
        ShirtView.ClubBadge => "a close-up of the club badge (crest) and the fabric pattern around it",
        ShirtView.ManufacturerLogo => "a close-up of the manufacturer's logo and the fabric pattern around it",
        ShirtView.Sponsor => "a close-up of the front sponsor and the fabric pattern around it",
        ShirtView.LeftSleeve => "a close-up of the left sleeve (as worn), with any sleeve sponsor, patch, cuff and seams",
        ShirtView.RightSleeve => "a close-up of the right sleeve (as worn), with any sleeve sponsor, patch, cuff and seams",
        ShirtView.Sleeve => "a close-up of a sleeve, with any sleeve sponsor, patch, cuff and seams",
        _ => "a close-up of a detail of the shirt",
    };
}
