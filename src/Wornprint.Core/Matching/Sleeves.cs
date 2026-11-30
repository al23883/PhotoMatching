namespace Wornprint.Core.Matching;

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

    public static string Describe(string? sleeve) => sleeve switch
    {
        Short => "short-sleeved",
        ShortWithBaseLayer => "short-sleeved, worn over a long-sleeved base layer",
        Long => "long-sleeved",
        _ => "sleeve length not known",
    };
}
