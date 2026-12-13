namespace Wornprint.Core;

public class ClaudeOptions
{
    public const string Section = "Claude";

    // The API key is not configured here: each company keeps its own, set under Company Settings > AI.
    public string Model { get; set; } = "claude-sonnet-5-5";

    // Effort per stage. Fingerprinting and comparison are the accuracy-critical steps.
    public string FingerprintEffort { get; set; } = "high";
    public string ScanEffort { get; set; } = "low";
    public string CompareEffort { get; set; } = "high";
    public string ReportEffort { get; set; } = "medium";

    /// <summary>
    /// How many Claude requests a run sends at once, scans and comparisons together (they overlap). Each request
    /// mostly waits on Claude, so more at once is faster; the limit is your Anthropic account's rate limits.
    /// Requests refused for rate limits are retried by the client.
    /// </summary>
    public int MaxParallelRequests { get; set; } = 12;

    /// <summary>
    /// How many full-resolution close-ups the model may request per call. Zooming is what lets it see tonal
    /// patterns, creases and mud; each zoom costs roughly one extra image.
    /// </summary>
    public int FingerprintMaxZooms { get; set; } = 14;
    public int CompareMaxZooms { get; set; } = 8;

    // ---- Feature alignment --------------------------------------------------------------------------------
    // The reference shirt is lined up with the match shirt from the logo, crest and sponsor positions (done in code,
    // no AI cost), so each feature's spot on the match photo can be predicted and shown beside the reference
    // close-up of the same feature. Reference close-ups are prompt-cached (paid once per run); each comparison adds
    // one small crop per feature it can line up, and in return drops the pattern-enhanced whole-shirt close-up and
    // needs fewer zooms.
    public bool AlignedCloseUps { get; set; } = true;
    /// <summary>How many features (permanent, most distinctive first) get aligned close-ups.</summary>
    public int AlignedMaxFeatures { get; set; } = 10;
    /// <summary>Long edge of each aligned close-up in pixels; ~700 px is about 600 image tokens.</summary>
    public int AlignedCropEdge { get; set; } = 700;
    /// <summary>Zoom cap for a comparison whose features were lined up (they need far fewer zooms to find).</summary>
    public int CompareMaxZoomsAligned { get; set; } = 5;

    /// <summary>Images over this many bytes are re-encoded smaller before upload (API limit is 5 MB per image).</summary>
    public int MaxImageBytes { get; set; } = 4_500_000;
    /// <summary>Longest edge in pixels sent to the model. Keep high: fine detail is what photo-matching relies on.</summary>
    public int MaxImageEdge { get; set; } = 2576;
    /// <summary>
    /// Optional smaller long edge for each library photo in the scan, and for the whole match photo in the
    /// comparison (its close-ups and zooms stay at full resolution). Null = <see cref="MaxImageEdge"/>. A photo at
    /// 2576 px costs up to ~4,800 image tokens; at 1568 px about 2,300. Lower values save tokens on every photo but
    /// make distant numbers harder to read in the scan.
    /// </summary>
    public int? ScanImageEdge { get; set; }
    public int? CompareMatchImageEdge { get; set; }

    // ---- Economy mode (large libraries at low cost) ------------------------------------------------------
    // Scan with a small model and pre-screen candidates on the paired pattern close-ups with a mid-size model,
    // both through the Message Batches API (half price, results within minutes to hours). Only candidates the
    // pre-screen can't rule out get the full comparison on the main model.
    public string EconomyScanModel { get; set; } = "claude-haiku-5-5";

    /// <summary>
    /// After the normal comparison, re-check the photos still in the running side by side with the reference, each
    /// landmark area framed the same way on both shirts, feature by feature at the finest level the photo allows.
    /// Catches shirts of the same kit that look the same at a glance. Off by default: on small agency photos it mostly
    /// answers "can't tell" (so matches drop to Inconclusive) and adds about $2 a run. Turn on per environment to try it.
    /// </summary>
    public bool FineCheck { get; set; } = false;
    /// <summary>At most this many photos get the fine check (about $0.10-0.15 each), best-placed games first.</summary>
    public int FineCheckMaxPhotos { get; set; } = 8;
    /// <summary>At most this many features are fine-checked per photo: placement and pattern features first.</summary>
    public int FineCheckMaxFeatures { get; set; } = 12;
    public string FineCheckEffort { get; set; } = "high";
    public int FineCheckMaxZooms { get; set; } = 4;
    /// <summary>Finds the logo, crest and sponsor on a match shirt when the scan didn't (economy scans don't): a cheap call.</summary>
    public string FineCheckLocateModel { get; set; } = "claude-sonnet-5-5";
    public string EconomyScanEffort { get; set; } = "low";
    public string EconomyPrescreenModel { get; set; } = "claude-sonnet-5-5";
    public string EconomyPrescreenEffort { get; set; } = "medium";
    /// <summary>Zooms the pre-screen may use to find and inspect the logo, crest and sponsor areas.</summary>
    public int EconomyPrescreenMaxZooms { get; set; } = 4;
    /// <summary>
    /// Economy jobs with at least this many requests use the Batch API (a further 50% off, but queued for minutes to
    /// hours). Smaller jobs run immediately on the cheap models, which is where most of the saving is anyway.
    /// </summary>
    public int BatchMinItems { get; set; } = 100;
    /// <summary>How often to check whether a batch has finished.</summary>
    public int BatchPollSeconds { get; set; } = 30;
}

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

public class StorageOptions
{
    public const string Section = "Storage";
    /// <summary>Where uploaded reference photos are stored. Relative paths are resolved from the API content root.</summary>
    public string Root { get; set; } = "App_Data";
}
