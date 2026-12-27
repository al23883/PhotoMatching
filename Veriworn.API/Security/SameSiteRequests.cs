using Microsoft.Net.Http.Headers;

namespace Veriworn.API.Security;

/// <summary>
/// Refuses changes asked for by another website in a signed-in person's browser (cross-site request forgery). The
/// sign-in cookie's SameSite setting stops most of these; this also covers sites on a sister address and signing someone
/// in to an account that isn't theirs.
/// </summary>
public static class SameSiteRequests
{
    public static IApplicationBuilder UseSameSiteRequests(this IApplicationBuilder app) => app.Use((http, next) =>
    {
        if (!IsForged(http.Request)) return next(http);
        http.Response.StatusCode = StatusCodes.Status403Forbidden;
        return http.Response.WriteAsJsonAsync("That request came from another website, so it was refused.");
    });

    public static bool IsForged(HttpRequest request)
    {
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method)) return false;
        // Browsers say where a request came from and pages can't change it.
        var site = request.Headers["Sec-Fetch-Site"].ToString();
        if (site.Length > 0) return site is not ("same-origin" or "none");
        // Not sent over plain http, or by old browsers: those still send Origin. Neither means it isn't a browser.
        var origin = request.Headers[HeaderNames.Origin].ToString();
        return origin.Length > 0 && !(Uri.TryCreate(origin, UriKind.Absolute, out var from)
            && string.Equals(from.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase));
    }
}
