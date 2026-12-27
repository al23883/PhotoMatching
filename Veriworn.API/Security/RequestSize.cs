using Microsoft.AspNetCore.Http.Features;

namespace Veriworn.API.Security;

/// <summary>
/// Only uploads may use the site's full 200 MB. Anything else is text and is read into memory whole, so a few huge
/// ones could otherwise bring the server down.
/// </summary>
public static class RequestSize
{
    /// <summary>Room for a report builder with a signature picture in it, the largest thing the web app sends as text.</summary>
    public const long MaxText = 20_000_000;

    public static IApplicationBuilder UseRequestSizeLimit(this IApplicationBuilder app) => app.Use((http, next) =>
    {
        Limit(http);
        return next(http);
    });

    public static void Limit(HttpContext http)
    {
        if (http.Request.HasFormContentType) return;
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size) size.MaxRequestBodySize = MaxText;
    }
}
