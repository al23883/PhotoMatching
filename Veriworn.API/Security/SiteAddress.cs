namespace Veriworn.API.Security;

/// <summary>The address printed on issued reports and in their QR codes.</summary>
public static class SiteAddress
{
    /// <summary>
    /// The address the web app says it is at, if this request came to that same address; otherwise the request's own. So
    /// nobody can issue a report whose QR code leads to a look-alike site.
    /// </summary>
    public static string Of(HttpRequest request, string? claimed) =>
        Uri.TryCreate(claimed, UriKind.Absolute, out var u) && string.Equals(u.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase)
            ? claimed! : $"{request.Scheme}://{request.Host}";
}
