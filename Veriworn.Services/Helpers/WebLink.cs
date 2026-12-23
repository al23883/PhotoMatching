namespace Veriworn.Services.Helpers;

/// <summary>Web addresses typed by people, for the report.</summary>
public static class WebLink
{
    private const int Max = 1000;

    /// <summary>
    /// The address tidied up, or null when blank. http:// and https:// are both accepted; one typed without either is
    /// taken as https://. False when it isn't a web address.
    /// </summary>
    public static bool TryClean(string? text, out string? url)
    {
        url = Text.Clean(text, Max);
        if (url is null) return true;
        if (!url.Contains("://")) url = $"https://{url.TrimStart('/')}";
        return Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);
    }

    public static string NotAnAddress(string? url) => $"\"{url}\" isn't a web address: links start with http:// or https://.";
}
