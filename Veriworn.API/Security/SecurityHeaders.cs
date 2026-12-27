namespace Veriworn.API.Security;

/// <summary>
/// Headers that tell the browser what a page of this site may do. They go on every response: pages, API answers and
/// stored files alike.
/// </summary>
public static class SecurityHeaders
{
    /// <summary>
    /// Only this site's own scripts run, so text that slipped into a page as HTML could do nothing. Inline styles stay
    /// allowed: Vue, Quasar and the PDF maker set them. Pictures may also be made in the browser (data: and blob:).
    /// </summary>
    public const string ContentPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; font-src 'self' data:; " +
        "connect-src 'self' data: blob:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) => app.Use((http, next) =>
    {
        http.Response.OnStarting(() => { Apply(http); return Task.CompletedTask; });
        return next(http);
    });

    public static void Apply(HttpContext http)
    {
        var h = http.Response.Headers;
        h.ContentSecurityPolicy = ContentPolicy;
        h.XContentTypeOptions = "nosniff";                 // an upload is only ever what its type says, never a page
        h.XFrameOptions = "DENY";                          // no other site can put this one in a frame and trick clicks
        h["Referrer-Policy"] = "strict-origin-when-cross-origin";
        h["Permissions-Policy"] = "camera=(self), microphone=(), geolocation=(), payment=()";
        h["Cross-Origin-Opener-Policy"] = "same-origin";
        h["Cross-Origin-Resource-Policy"] = http.Request.Path.StartsWithSegments("/api/verify") ? "cross-origin" : "same-origin";   // issued reports are public
        // Answers hold a company's data, so nothing in between may keep them, nor a shared computer after signing out. A
        // photo (it has an ETag) may be kept by the browser, which asks again each time whether it may still show it.
        if (http.Request.Path.StartsWithSegments("/api") && h.CacheControl.Count == 0) h.CacheControl = h.ETag.Count > 0 ? "private, no-cache" : "no-store";
    }
}
