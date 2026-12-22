using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Veriworn.API.Helpers;

/// <summary>The audit log's developer information: a request and how it went, as JSON.</summary>
public static class RequestDetails
{
    private const int MaxRequest = 8000;
    private const int MaxText = 4000;

    // Only ever shown as text, so names and punctuation can stay readable instead of being escaped.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <param name="message">The reason sent back with a failure.</param>
    /// <param name="request">What was asked for, or null when it isn't to be kept.</param>
    public static string ToJson(HttpContext http, int status, long durationMs, string? message, Exception? error, IDictionary<string, object?>? request) =>
        JsonSerializer.Serialize(new
        {
            http.Request.Method,
            Path = http.Request.Path.Value,
            Status = status,
            DurationMs = durationMs,
            Message = Cut(message),
            Exception = Cut(error?.ToString()),
            Request = request is null ? null : Kept(request),
            IpAddress = IpAddress(http),
            UserAgent = Cut(http.Request.Headers.UserAgent.ToString()),
            TraceId = http.TraceIdentifier,
        }, Json);

    /// <summary>Where the request came from. IPv4 addresses are written the usual way, not as "::ffff:1.2.3.4".</summary>
    public static string? IpAddress(HttpContext http) =>
        http.Connection.RemoteIpAddress is { } ip ? (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString() : null;

    private static object? Kept(IDictionary<string, object?> request)
    {
        // Ids are already in the path, and a cancellation token isn't something anyone asked for.
        var body = request.Values.FirstOrDefault(v => v is not null and not string and not CancellationToken && !v.GetType().IsPrimitive);
        if (body is null) return null;
        var json = JsonSerializer.SerializeToElement(body, body.GetType(), Json);
        return json.GetRawText().Length <= MaxRequest ? json : $"Too long to keep ({json.GetRawText().Length} characters)";
    }

    private static string? Cut(string? s) => string.IsNullOrEmpty(s) ? null : s.Length <= MaxText ? s : s[..MaxText];
}
