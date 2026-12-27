using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Models.Data;

namespace Veriworn.Mws;

/// <summary>
/// Collects player shirt sizes from the football shirts on mws.com (formerly matchwornshirt.com), slowly and politely.
/// <list type="number">
/// <item>Reads robots.txt and keeps to it (see <see cref="SpiderHttp"/> for the request manners).</item>
/// <item>Finds product pages in the site's English product sitemaps and adds new ones to its queue (ScrapePages), the checkpoint.</item>
/// <item>Fetches each pending page in turn, keeps football shirts that give a size (others are marked skipped), and writes
/// the record keyed on the product id, so nothing is ever added twice.</item>
/// </list>
/// Stopping (or a crash) loses nothing: the next run carries on from the next pending page. "From scratch" queues every
/// page again; records are still updated in place, not duplicated. If the site refuses us the run stops and says why.
/// One run at a time, across the API and the console app.
/// </summary>
public sealed partial class SizeSpider(VeriwornDbContext db, SpiderOptions options)
{
    /// <summary>A run that hasn't reported in for this long is taken to have died with its process. It reports in after each page or list of pages,
    /// which can take several minutes when a page is tried again.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(10);

    /// <summary>For tests: what answers the requests instead of the site, and how to wait between them.</summary>
    internal HttpMessageHandler? Handler { get; init; }
    internal Func<TimeSpan, CancellationToken, Task>? Delay { get; init; }

    private static readonly SemaphoreSlim Gate = new(1, 1);

    [GeneratedRegex(@"/sitemap-products-(live|archive)\.xml$", RegexOptions.IgnoreCase)]
    private static partial Regex ProductSitemap();

    /// <summary>Runs the spider until the queue is empty, the page limit is reached, it is cancelled or the site blocks it.</summary>
    /// <param name="onLog">Called with each log line as it is written (the console app prints them).</param>
    /// <returns>The finished run, or null when another run is already going.</returns>
    public async Task<ScrapeRun?> RunAsync(bool fromScratch, string? startedBy, CancellationToken ct, Action<string>? onLog = null)
    {
        if (!await Gate.WaitAsync(0, CancellationToken.None)) return null;
        try
        {
            await MarkDeadRunsAsync();
            var cutoff = DateTime.UtcNow - StaleAfter;
            if (await db.ScrapeRuns.AnyAsync(r => r.Status == ScrapeRunStatus.Running && r.HeartbeatUtc > cutoff, CancellationToken.None)) return null;

            var log = new RunLog();
            if (onLog is not null) log.Written += onLog;
            var run = new ScrapeRun { Status = ScrapeRunStatus.Running, FromScratch = fromScratch, StartedBy = startedBy };
            db.ScrapeRuns.Add(run);
            await db.SaveChangesAsync(CancellationToken.None);
            return await CrawlAsync(run, log, ct);
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>Marks runs whose process stopped reporting as failed, so they don't look like they are still going.</summary>
    public async Task MarkDeadRunsAsync()
    {
        var cutoff = DateTime.UtcNow - StaleAfter;
        await db.ScrapeRuns.Where(r => r.Status == ScrapeRunStatus.Running && r.HeartbeatUtc < cutoff)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, ScrapeRunStatus.Failed)
                .SetProperty(r => r.StopReason, "The process running it ended without finishing. Start again to carry on from the checkpoint.")
                .SetProperty(r => r.FinishedUtc, r => r.HeartbeatUtc));
    }

    private async Task<ScrapeRun> CrawlAsync(ScrapeRun run, RunLog log, CancellationToken ct)
    {
        using var http = new SpiderHttp(options, log, Handler, Delay);
        var baseUri = new Uri(options.BaseUrl);
        try
        {
            log.Add($"Starting{(run.FromScratch ? " from scratch" : " from the checkpoint")} as \"{options.UserAgent}\", waiting {options.MinDelaySeconds:0}-{options.MaxDelaySeconds:0}s between requests.");
            var source = await SourceAsync(baseUri, ct);

            // 1. robots.txt
            var robots = await http.GetAsync(new Uri(baseUri, "/robots.txt").ToString(), ct);
            if (robots.Ok) http.Robots = RobotsTxt.Parse(robots.Body, options.UserAgent);
            else if ((int)robots.Status >= 500) throw new InvalidOperationException($"robots.txt answered {(int)robots.Status}; not crawling without it.");
            log.Add(robots.Ok ? $"Read robots.txt{(http.Robots.CrawlDelaySeconds is { } cd ? $" (Crawl-delay {cd}s)" : "")}." : "No robots.txt; nothing is disallowed.");
            await SaveRunAsync(run, log, ct);

            // 2. Queue: from scratch, every page again; then add what the sitemaps list.
            if (run.FromScratch)
            {
                var reset = await db.ScrapePages.Where(p => p.SourceId == source.SourceId)
                    .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, ScrapePageStatus.Pending).SetProperty(p => p.Note, (string?)null), ct);
                log.Add($"Queued all {reset} known pages again.");
            }
            await DiscoverAsync(http, baseUri, source, run, log, ct);

            // 3. Pages
            var writer = new SizeRecordWriter(db, source, log);
            await writer.LoadAsync(ct);
            run.PagesTotal = await db.ScrapePages.CountAsync(p => p.SourceId == source.SourceId, ct);
            run.PagesFinished = await db.ScrapePages.CountAsync(p => p.SourceId == source.SourceId && (p.Status == ScrapePageStatus.Done || p.Status == ScrapePageStatus.Skipped), ct);
            await SaveRunAsync(run, log, ct);

            var failuresInARow = 0;
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                if (options.MaxPages is { } max && run.PagesFetched >= max)
                    return await FinishAsync(run, log, ScrapeRunStatus.Stopped, $"Page limit reached ({max} pages). Start again to carry on.");
                var page = await db.ScrapePages.Where(p => p.SourceId == source.SourceId && p.Status == ScrapePageStatus.Pending)
                    .OrderBy(p => p.PageId).FirstOrDefaultAsync(ct);
                if (page is null) return await FinishAsync(run, log, ScrapeRunStatus.Completed, "Every page has been read.");

                var ok = await FetchPageAsync(http, writer, run, page, baseUri, log, ct);
                failuresInARow = ok ? 0 : failuresInARow + 1;
                await SaveRunAsync(run, log, ct);
                if (failuresInARow >= options.MaxConsecutiveFailures)
                    return await FinishAsync(run, log, ScrapeRunStatus.Failed, $"{failuresInARow} pages failed in a row; stopping. Start again later to carry on.");
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return await FinishAsync(run, log, ScrapeRunStatus.Stopped, "Stopped. Start again to carry on from the checkpoint.");
        }
        catch (SpiderBlockedException ex)
        {
            run.LastError = Cut(ex.Message, 2000);
            return await FinishAsync(run, log, ScrapeRunStatus.Blocked, Cut(ex.Message, 500));
        }
        catch (Exception ex)
        {
            run.LastError = Cut($"{ex.GetType().Name}: {ex.Message}", 2000);
            return await FinishAsync(run, log, ScrapeRunStatus.Failed, Cut(ex.Message, 500));
        }
    }

    /// <summary>Fetches and records one page. False when it failed (and stays failed until the next run queues it again).</summary>
    private async Task<bool> FetchPageAsync(SpiderHttp http, SizeRecordWriter writer, ScrapeRun run, ScrapePage page, Uri baseUri, RunLog log, CancellationToken ct)
    {
        page.Attempts++;
        if (!new Uri(page.Url).Host.Equals(baseUri.Host, StringComparison.OrdinalIgnoreCase) || !http.IsAllowed(page.Url))
        {
            Mark(page, ScrapePageStatus.Skipped, "robots.txt disallows it, or it is on another site");
            run.PagesSkipped++;
            run.PagesFinished++;
            return true;
        }

        SpiderResponse res;
        try
        {
            res = await http.GetAsync(page.Url, ct);
        }
        catch (HttpRequestException ex)
        {
            Mark(page, ScrapePageStatus.Failed, ex.Message);
            run.PagesFailed++;
            run.LastError = Cut($"{page.Url}: {ex.Message}", 2000);
            log.Add($"Failed {page.Url}: {ex.Message}");
            return false;
        }
        run.PagesFetched++;
        page.FetchedUtc = DateTime.UtcNow;
        page.FetchedLastModified = page.LastModified;

        if (res.Status is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            Mark(page, ScrapePageStatus.Skipped, $"gone ({(int)res.Status})");
            run.PagesSkipped++;
            run.PagesFinished++;
            return true;
        }
        if (!res.Ok)
        {
            Mark(page, ScrapePageStatus.Failed, $"{(int)res.Status} {res.Status}");
            run.PagesFailed++;
            run.LastError = Cut($"{page.Url}: {(int)res.Status} {res.Status}", 2000);
            log.Add($"Failed {page.Url}: {(int)res.Status}");
            return false;
        }

        try
        {
            var (product, skip) = MwsProductParser.Parse(res.Body, page.Url);
            if (product is null)
            {
                Mark(page, ScrapePageStatus.Skipped, skip);
                run.PagesSkipped++;
            }
            else
            {
                var outcome = writer.Write(product, run);
                if (outcome == SizeWriteOutcome.Added) run.RecordsAdded++;
                else if (outcome == SizeWriteOutcome.Updated) run.RecordsUpdated++;
                else run.RecordsUnchanged++;
                Mark(page, ScrapePageStatus.Done, null);
                log.Add($"{outcome}: {product.Player}, size {product.Size}, {product.Team ?? "no team"}, {product.Game ?? "no game"}{(product.Date is { } d ? $" ({d:yyyy-MM-dd})" : "")}.");
            }
            run.PagesFinished++;
            return true;
        }
        catch (Exception ex)
        {
            Mark(page, ScrapePageStatus.Failed, $"couldn't read the page: {ex.Message}");
            run.PagesFailed++;
            run.LastError = Cut($"{page.Url}: {ex.Message}", 2000);
            log.Add($"Couldn't read {page.Url}: {ex.Message}");
            return false;
        }
    }

    /// <summary>Adds the product pages listed in the English product sitemaps to the queue, and queues changed or failed pages again.</summary>
    private async Task DiscoverAsync(SpiderHttp http, Uri baseUri, DataSource source, ScrapeRun run, RunLog log, CancellationToken ct)
    {
        var indexes = http.Robots.Sitemaps.Count > 0 ? http.Robots.Sitemaps.ToList() : [new Uri(baseUri, "/sitemap_index.xml").ToString()];
        var sitemaps = new List<string>();
        foreach (var index in indexes.Where(http.IsAllowed))
        {
            var res = await http.GetAsync(index, ct);
            await SaveRunAsync(run, log, ct);
            if (!res.Ok) { log.Add($"Sitemap index {index} answered {(int)res.Status}."); continue; }
            sitemaps.AddRange(SitemapReader.Read(res.Body).Select(e => e.Url).Where(u => ProductSitemap().IsMatch(new Uri(u).AbsolutePath)));
        }
        if (sitemaps.Count == 0) throw new InvalidOperationException("No product sitemaps found; the site may have changed.");

        var known = await db.ScrapePages.Where(p => p.SourceId == source.SourceId).ToDictionaryAsync(p => p.Url, ct);
        int added = 0, requeued = 0;
        foreach (var sitemap in sitemaps.Distinct().Where(http.IsAllowed))
        {
            var res = await http.GetAsync(sitemap, ct);
            await SaveRunAsync(run, log, ct);
            if (!res.Ok) { log.Add($"Sitemap {sitemap} answered {(int)res.Status}; skipped this time."); continue; }
            foreach (var entry in SitemapReader.Read(res.Body))
            {
                if (entry.Url.Length > 450 || !Uri.TryCreate(entry.Url, UriKind.Absolute, out var u) || !u.AbsolutePath.StartsWith("/product/")) continue;
                if (!known.TryGetValue(entry.Url, out var page))
                {
                    page = new ScrapePage { SourceId = source.SourceId, Url = entry.Url, LastModified = entry.LastModified, Status = ScrapePageStatus.Pending };
                    db.ScrapePages.Add(page);
                    known[entry.Url] = page;
                    added++;
                    continue;
                }
                page.LastModified = entry.LastModified;
                var changed = page.Status is ScrapePageStatus.Done or ScrapePageStatus.Skipped && entry.LastModified > page.FetchedLastModified;
                if (changed || page.Status == ScrapePageStatus.Failed)
                {
                    page.Status = ScrapePageStatus.Pending;
                    requeued++;
                }
            }
            await db.SaveChangesAsync(ct);
        }
        log.Add($"Read {sitemaps.Distinct().Count()} product sitemaps: {added} new pages, {requeued} changed or failed pages queued again, {known.Count} known in all.");
    }

    private async Task<DataSource> SourceAsync(Uri baseUri, CancellationToken ct)
    {
        var source = await db.DataSources.FirstOrDefaultAsync(s => s.Name == options.SourceName, ct);
        if (source is not null) return source;
        source = new DataSource { Name = options.SourceName, BaseUrl = baseUri.GetLeftPart(UriPartial.Authority), Notes = "Football shirts read by the size spider (formerly matchwornshirt.com)." };
        db.DataSources.Add(source);
        await db.SaveChangesAsync(ct);
        return source;
    }

    private static void Mark(ScrapePage page, ScrapePageStatus status, string? note)
    {
        page.Status = status;
        page.Note = Cut(note, 500);
    }

    /// <summary>Saves the page and record changes with the run's progress and log, as one checkpoint.</summary>
    private async Task SaveRunAsync(ScrapeRun run, RunLog log, CancellationToken ct)
    {
        run.HeartbeatUtc = DateTime.UtcNow;
        run.Log = log.ToString();
        await db.SaveChangesAsync(ct);
    }

    private async Task<ScrapeRun> FinishAsync(ScrapeRun run, RunLog log, ScrapeRunStatus status, string? reason)
    {
        log.Add($"{status}: {reason}");
        run.Status = status;
        run.StopReason = reason;
        run.FinishedUtc = run.HeartbeatUtc = DateTime.UtcNow;
        run.Log = log.ToString();
        try
        {
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            // Whatever couldn't be saved is dropped (that page stays pending); the run itself must still be recorded.
            var counts = run;
            db.ChangeTracker.Clear();
            var row = await db.ScrapeRuns.SingleAsync(r => r.RunId == counts.RunId);
            db.Entry(row).CurrentValues.SetValues(counts);
            row.LastError = Cut($"Saving the last page failed: {ex.Message}", 2000);
            await db.SaveChangesAsync(CancellationToken.None);
            return row;
        }
        return run;
    }

    private static string? Cut(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
