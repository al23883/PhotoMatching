using System.Net;

namespace Wornprint.Data.Services;

/// <summary>What a page fetch returned: its status and body (the final URL after redirects).</summary>
public sealed record SpiderResponse(HttpStatusCode Status, string Body, string FinalUrl)
{
    public bool Ok => (int)Status is >= 200 and < 300;
}
