namespace Veriworn.Core.Helpers;

/// <summary>
/// Prices in USD per million tokens, used to report what each run cost. Update if prices change.
/// Cache writes are 1.25x input; batch requests are half price.
/// </summary>
public static class Pricing
{
    private static readonly Dictionary<string, (decimal In, decimal Out, decimal CacheRead)> Rates = new()
    {
        ["claude-opus-5-5"] = (4.00m, 20.00m, 0.20m),
        ["claude-sonnet-5-5"] = (2.00m, 10.00m, 0.20m),
        ["claude-haiku-5-5"] = (0.10m, 0.50m, 0.01m),
    };

    /// <summary>The models a run can be started with (the main model: fingerprint, compare, report).</summary>
    public static IReadOnlyCollection<string> Models => Rates.Keys;

    public static decimal Cost(string model, long input, long cacheRead, long cacheWrite, long output, bool batch)
    {
        var r = Rates.TryGetValue(model, out var v) ? v : Rates["claude-opus-5-5"];
        var cost = (input * r.In + cacheWrite * r.In * 1.25m + cacheRead * r.CacheRead + output * r.Out) / 1_000_000m;
        return batch ? cost / 2 : cost;
    }
}
