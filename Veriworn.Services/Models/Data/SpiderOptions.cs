namespace Veriworn.Services.Models.Data;

/// <summary>
/// How the shirt-size spider behaves. The defaults are deliberately slow: the job can take days, and that's fine.
/// Bound from the "SizeSpider" configuration section in the API; the console app sets them from its arguments.
/// </summary>
public sealed class SpiderOptions
{
    public const string Section = "SizeSpider";

    /// <summary>The site to read. matchwornshirt.com redirects here.</summary>
    public string BaseUrl { get; set; } = "https://mws.com";
    /// <summary>The DataSources name the records are filed under.</summary>
    public string SourceName { get; set; } = "mws.com";
    /// <summary>One fixed, honest User-Agent naming the bot. Never rotated or disguised as a browser.</summary>
    public string UserAgent { get; set; } = "VeriwornSizeBot/1.0 (shirt size research; one request every minute or so)";
    /// <summary>The wait between requests is picked at random between these (seconds); robots.txt Crawl-delay raises the minimum.</summary>
    public double MinDelaySeconds { get; set; } = 45;
    public double MaxDelaySeconds { get; set; } = 120;
    /// <summary>Stop after fetching this many product pages in one run (null: no limit). For trying it on a small range.</summary>
    public int? MaxPages { get; set; }
    /// <summary>How many 429/503 responses in a row, each followed by a longer pause, before the run stops as blocked.</summary>
    public int MaxRateLimitRetries { get; set; } = 3;
    /// <summary>How many pages in a row can fail (server errors, timeouts) before the run gives up.</summary>
    public int MaxConsecutiveFailures { get; set; } = 10;
}
