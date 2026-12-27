using System.Collections.Concurrent;
using System.Net;

namespace Veriworn.Tests.Support;

/// <summary>Stands in for the internet: answers each address with what a test sets, and nothing leaves the machine.</summary>
public sealed class FakeWeb : HttpMessageHandler
{
    /// <summary>What each path answers; several answers are given one after the other, the last one from then on.</summary>
    private readonly ConcurrentDictionary<string, Queue<Func<HttpResponseMessage>>> pages = new();

    public ConcurrentQueue<(string Path, string Body)> Requests { get; } = new();

    public FakeWeb On(string path, params Func<HttpResponseMessage>[] answers) { pages[path] = new(answers); return this; }
    public FakeWeb On(string path, string body, HttpStatusCode status = HttpStatusCode.OK, string type = "text/html") => On(path, () => Answer(body, status, type));

    public static HttpResponseMessage Answer(string body, HttpStatusCode status = HttpStatusCode.OK, string type = "text/html") =>
        new(status) { Content = new StringContent(body, System.Text.Encoding.UTF8, type) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var path = request.RequestUri!.PathAndQuery;
        Requests.Enqueue((path, request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
        if (!pages.TryGetValue(path, out var answers) && !pages.TryGetValue(request.RequestUri.AbsolutePath, out answers)) return new HttpResponseMessage(HttpStatusCode.NotFound) { RequestMessage = request, Content = new StringContent("") };
        Func<HttpResponseMessage> next;
        lock (answers) next = answers.Count > 1 ? answers.Dequeue() : answers.Peek();
        var response = next();
        response.RequestMessage = request;
        return response;
    }
}
