using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Veriworn.Tests.Support;

/// <summary>Talking to the API as the web app does.</summary>
public static class Json
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static StringContent Body(object? value) => new(JsonSerializer.Serialize(value, Options), Encoding.UTF8, "application/json");

    public static async Task<JsonElement> ReadAsync(this HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {response.RequestMessage?.RequestUri}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement;
    }

    public static async Task<JsonElement> GetJsonAsync(this HttpClient http, string url) => await (await http.GetAsync(url)).ReadAsync();
    public static async Task<JsonElement> PostJsonAsync(this HttpClient http, string url, object? body = null) => await (await http.PostAsync(url, Body(body))).ReadAsync();
    public static async Task<JsonElement> PutJsonAsync(this HttpClient http, string url, object? body = null) => await (await http.PutAsync(url, Body(body))).ReadAsync();

    /// <summary>What it said no with: the status and the message shown to the person.</summary>
    public static async Task<(int Status, string Message)> RefusedAsync(this Task<HttpResponseMessage> request)
    {
        var response = await request;
        var text = await response.Content.ReadAsStringAsync();
        Assert.False(response.IsSuccessStatusCode, $"{response.RequestMessage?.RequestUri} was allowed: {text}");
        if (text.Length == 0) return ((int)response.StatusCode, "");
        var json = JsonDocument.Parse(text).RootElement;
        return ((int)response.StatusCode, json.ValueKind == JsonValueKind.String ? json.GetString()! : json.TryGetProperty("detail", out var d) ? d.GetString()! : text);
    }

    public static Task<HttpResponseMessage> PostAsync(this HttpClient http, string url, object body) => http.PostAsync(url, Body(body));
    public static Task<HttpResponseMessage> PutAsync(this HttpClient http, string url, object body) => http.PutAsync(url, Body(body));
    public static int Int(this JsonElement e, string name) => e.GetProperty(name).GetInt32();
    public static string? Str(this JsonElement e, string name) => e.GetProperty(name).GetString();

    /// <summary>A form with files, as an upload box sends it.</summary>
    public static MultipartFormDataContent Form(IEnumerable<(string Name, byte[] Bytes)> files, params (string Key, string Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (key, value) in fields) form.Add(new StringContent(value), key);
        foreach (var (name, bytes) in files)
        {
            var part = new ByteArrayContent(bytes);
            part.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(part, "files", name);
        }
        return form;
    }
}
