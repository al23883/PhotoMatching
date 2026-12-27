using System.Net;
using Veriworn.Services.Models.Data;

namespace Veriworn.Mws;

/// <summary>
/// The spider's only way onto the site, and where its manners live:
/// <list type="bullet">
/// <item>one fixed, honest User-Agent, no cookies kept, no browser disguise, no proxies;</item>
/// <item>robots.txt is honoured: disallowed URLs are never requested, and Crawl-delay raises the wait;</item>
/// <item>a random wait of several seconds before every request, one request at a time;</item>
/// <item>429 and 503 mean slow down: wait the Retry-After time (or a growing pause of minutes), and after a few in a row stop;</item>
/// <item>401/403 or a challenge page mean we are not welcome: stop at once (<see cref="SpiderBlockedException"/>).</item>
/// </list>
/// </summary>
public sealed class SpiderHttp : IDisposable
{
    private readonly HttpClient _http;
    private readonly SpiderOptions _options;
    private readonly RunLog _log;
    private readonly Random _random = new();
    private DateTime _nextRequestUtc = DateTime.MinValue;

    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    /// <param name="handler">Answers the requests instead of the site, for tests.</param>
    /// <param name="delay">How to wait; tests don't.</param>
    public SpiderHttp(SpiderOptions options, RunLog log, HttpMessageHandler? handler = null, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _delay = delay ?? Task.Delay;
        _options = options;
        _log = log;
        handler ??= new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            AllowAutoRedirect = true,
            MaxAutomaticRedirections = 5,
            UseCookies = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(10),
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
        _http.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xml;q=0.9,*/*;q=0.8");
        _http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-GB,en;q=0.8");
    }

    public RobotsTxt Robots { get; set; } = RobotsTxt.AllowAll;

    /// <summary>Whether robots.txt lets us fetch this URL.</summary>
    public bool IsAllowed(string url) => Robots.IsAllowed(new Uri(url).PathAndQuery);

    /// <summary>
    /// Fetches a URL after the polite wait. Returns the response for anything the caller can deal with (2xx, 404, other
    /// 4xx, a 5xx it has given up retrying); throws <see cref="SpiderBlockedException"/> when the site refuses us.
    /// </summary>
    public async Task<SpiderResponse> GetAsync(string url, CancellationToken ct)
    {
        var rateLimited = 0;
        var serverErrors = 0;
        while (true)
        {
            await WaitTurnAsync(ct);
            HttpResponseMessage res;
            try
            {
                res = await _http.GetAsync(url, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                if (++serverErrors > 2) throw new HttpRequestException($"{ex.GetType().Name}: {ex.Message}", ex);
                await PauseAsync(TimeSpan.FromSeconds(60 * serverErrors), $"network error ({ex.Message})", ct);
                continue;
            }

            using (res)
            {
                var body = await res.Content.ReadAsStringAsync(ct);
                var finalUrl = res.RequestMessage?.RequestUri?.ToString() ?? url;
                var status = (int)res.StatusCode;

                if (IsChallenge(res, body))
                    throw new SpiderBlockedException($"The site answered {status} with a bot challenge page for {url}. Stopping; the spider does not try to get past challenges.");
                if (res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
                    throw new SpiderBlockedException($"The site answered {status} {res.ReasonPhrase} for {url}. Stopping.");

                if (res.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                {
                    if (++rateLimited > _options.MaxRateLimitRetries)
                        throw new SpiderBlockedException($"The site kept answering {status} (too many requests) after {_options.MaxRateLimitRetries} pauses. Stopping.");
                    var wait = RetryAfter(res) ?? TimeSpan.FromMinutes(2 * Math.Pow(2, rateLimited - 1));
                    await PauseAsync(wait, $"{status} {res.ReasonPhrase}", ct);
                    continue;
                }
                if (status >= 500)
                {
                    if (++serverErrors > 2) return new SpiderResponse(res.StatusCode, body, finalUrl);
                    await PauseAsync(TimeSpan.FromSeconds(60 * serverErrors), $"{status} {res.ReasonPhrase}", ct);
                    continue;
                }
                return new SpiderResponse(res.StatusCode, body, finalUrl);
            }
        }
    }

    /// <summary>Waits until the next request is due: a random number of seconds after the last, never less than Crawl-delay.</summary>
    private async Task WaitTurnAsync(CancellationToken ct)
    {
        var min = Math.Max(_options.MinDelaySeconds, Robots.CrawlDelaySeconds ?? 0);
        var max = Math.Max(min, _options.MaxDelaySeconds);
        var wait = _nextRequestUtc - DateTime.UtcNow;
        if (wait > TimeSpan.Zero) await _delay(wait, ct);
        _nextRequestUtc = DateTime.UtcNow + TimeSpan.FromSeconds(min + _random.NextDouble() * (max - min));
    }

    private async Task PauseAsync(TimeSpan wait, string why, CancellationToken ct)
    {
        if (wait > TimeSpan.FromHours(1)) wait = TimeSpan.FromHours(1);
        _log.Add($"Backing off for {wait.TotalSeconds:0}s: {why}.");
        await _delay(wait, ct);
    }

    private static TimeSpan? RetryAfter(HttpResponseMessage res)
    {
        var ra = res.Headers.RetryAfter;
        if (ra?.Delta is { } delta) return delta;
        if (ra?.Date is { } date) return date - DateTimeOffset.UtcNow is var d && d > TimeSpan.Zero ? d : TimeSpan.FromSeconds(30);
        return null;
    }

    /// <summary>A bot-check page (Cloudflare or similar) rather than the content asked for.</summary>
    private static bool IsChallenge(HttpResponseMessage res, string body)
    {
        if (res.Headers.TryGetValues("cf-mitigated", out var v) && v.Any(x => x.Contains("challenge", StringComparison.OrdinalIgnoreCase))) return true;
        if ((int)res.StatusCode is 403 or 429 or 503 && body.Length < 100_000)
            return body.Contains("challenge-platform", StringComparison.OrdinalIgnoreCase)
                || body.Contains("<title>Just a moment", StringComparison.OrdinalIgnoreCase)
                || body.Contains("cf-chl-", StringComparison.OrdinalIgnoreCase);
        return false;
    }

    public void Dispose() => _http.Dispose();
}
