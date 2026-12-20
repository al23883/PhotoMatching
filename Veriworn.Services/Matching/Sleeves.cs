namespace Veriworn.Services.Matching;

public static class Sleeves
{
    public const string Short = "Short";
    public const string ShortWithBaseLayer = "ShortWithBaseLayer";
    public const string Long = "Long";
    public const string Unknown = "Unknown";

    public static string? ShirtSleeve(string? sleeve) => sleeve switch
    {
        Short or ShortWithBaseLayer => Short,
        Long => Long,
        _ => null,
    };

    public static string? Observed(string? sleeve) => sleeve is Short or ShortWithBaseLayer or Long or Unknown ? sleeve : null;

    public static bool Mismatch(string? shirt, string? observed) =>
        ShirtSleeve(shirt) is { } a && ShirtSleeve(observed) is { } b && a != b;

    /// <summary>
    /// Whether the quick scan's sleeve reading alone may rule a player out. A scan that calls a short-sleeved target's
    /// player "Long" is not trusted: a base layer in the shirt's colour easily reads as a long sleeve in a reduced
    /// photo, so the player goes on to the detailed comparison, which zooms in and judges the sleeve properly.
    /// A bare forearm (Short) or a visible hem (ShortWithBaseLayer) against a long-sleeved target is still decisive.
    /// </summary>
    public static bool ScanRulesOut(string? shirt, string? observed) =>
        Mismatch(shirt, observed) && !(ShirtSleeve(shirt) == Short && observed == Long);

    public static string Describe(string? sleeve) => sleeve switch
    {
        Short => "short-sleeved",
        ShortWithBaseLayer => "short-sleeved, worn over a long-sleeved base layer",
        Long => "long-sleeved",
        _ => "sleeve length not known",
    };
}
