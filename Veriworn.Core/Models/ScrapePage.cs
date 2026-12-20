using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>
/// A product page the spider knows about: its checkpoint. Pages are found in the site's sitemaps, fetched once, and marked
/// done or skipped, so a stopped run picks up at the next pending page. A page whose sitemap date changes is queued again.
/// </summary>
public class ScrapePage
{
    public int PageId { get; set; }
    public int SourceId { get; set; }
    public string Url { get; set; } = "";
    /// <summary>The page's last-modified date from the sitemap.</summary>
    public DateOnly? LastModified { get; set; }
    public ScrapePageStatus Status { get; set; }
    public int Attempts { get; set; }
    /// <summary>Why it was skipped, or the last error.</summary>
    public string? Note { get; set; }
    public DateTime DiscoveredUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FetchedUtc { get; set; }
    /// <summary>The sitemap date when the page was last fetched; a newer sitemap date queues it again.</summary>
    public DateOnly? FetchedLastModified { get; set; }
}
