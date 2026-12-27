using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Anthropic;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Veriworn.Claude;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Vision;
using Veriworn.Tests.Support;

namespace Veriworn.Tests;

/// <summary>What is sent to Claude and what is made of its answers. Claude's address is answered from memory: nothing is sent.</summary>
public sealed class ClaudeVisionClientTests
{
    private const string Messages = "/v1/messages", Batches = "/v1/messages/batches";
    private const string Schema = """{"type":"object","properties":{"point":{"type":"string"}}}""";
    private readonly FakeWeb web = new();
    private readonly FakeCallLog log = new();
    private readonly List<TimeSpan> waits = [];
    private readonly ClaudeOptions options = new() { BatchMinItems = 3, BatchPollSeconds = 1, MaxImageEdge = 1000 };

    private IClaudeVisionClient Client(bool logged = true)
    {
        var o = Options.Create(options);
        var images = new ImageLoader(o, new InMemoryFiles { [1] = TestPhoto.Jpeg(600, 600) });
        return new ClaudeVisionClient(o, images, NullLogger<ClaudeVisionClient>.Instance, logged ? log : null)
        {
            NewClient = key => new AnthropicClient { ApiKey = key, BaseUrl = "https://claude.test", HttpClient = new HttpClient(web), MaxRetries = 0 },
            Delay = (t, _) => { waits.Add(t); return Task.CompletedTask; },
        }.WithApiKey($"key-{Guid.NewGuid()}");
    }

    private static readonly object Usage = new { input_tokens = 100, output_tokens = 10, cache_read_input_tokens = 50, cache_creation_input_tokens = 20 };
    private static object Message(string stop, params object[] content) => new
    {
        id = "msg_1", type = "message", role = "assistant", model = "claude-sonnet-5-5", stop_reason = stop, stop_sequence = (string?)null,
        stop_details = stop == "refusal" ? new { type = "refusal", category = "cyber", explanation = "not this" } : null, content, usage = Usage,
    };
    private static object Text(string text) => new { type = "text", text, citations = (object?)null };
    private static object Answer(string point = "a tear") => Message("end_turn", Text(JsonSerializer.Serialize(new { point, detail = "by the crest" })));
    private static Func<HttpResponseMessage> Json(object body, HttpStatusCode status = HttpStatusCode.OK) => () => FakeWeb.Answer(JsonSerializer.Serialize(body), status, "application/json");
    private static Func<HttpResponseMessage> Error(int status, string type, string message) => Json(new { type = "error", error = new { type, message } }, (HttpStatusCode)status);
    private JsonNode Sent(int n) => JsonNode.Parse(web.Requests.ElementAt(n).Body)!;

    private static readonly IReadOnlyList<VisionPart> Parts = [VisionPart.FromText("Look", cacheAfter: true), VisionPart.FromImage(1), VisionPart.FromCrop(1, [100, 100, 300, 300], enhanced: true), new(), VisionPart.FromCrop(1, [0, 0, 500, 500])];
    private static Task<VisionResult<ReportPoint>> AskAsync(IClaudeVisionClient c, string effort = "high", string? model = null, int zooms = 0) =>
        c.RequestAsync<ReportPoint>("scan", "Be careful.", Parts, Schema, effort, zooms > 0 ? new Dictionary<string, int> { ["match"] = 1, ["gone"] = 99 } : null, zooms, default, model);

    [Fact]
    public async Task An_answer_comes_back_read_costed_and_logged_without_the_photos()
    {
        web.On(Messages, Json(Answer()));
        var r = await Client().RequestAsync<ReportPoint>("scan", "Be careful.", Parts, Schema, "low", default);
        Assert.Equal((new ReportPoint("a tear", "by the crest"), 170L, 10L, 0), (r.Value, r.InputTokens, r.OutputTokens, r.Zooms));
        Assert.True(r.CostUsd > 0);
        Assert.Equal(5, Sent(0)["messages"]![0]!["content"]!.AsArray().Count);
        var entry = Assert.Single(log.Entries);
        Assert.Equal(("message", "end_turn", "msg_1", 100L), (entry.Kind, entry.StopReason, entry.MessageId, entry.InputTokens));
        Assert.Contains("[image: file 1 (600x600)]", entry.RequestJson);
        Assert.Contains("pattern-enhanced", entry.RequestJson);
        Assert.DoesNotContain("/9j/", entry.RequestJson);   // how a JPEG starts in base64
        Assert.Contains("omitted: 4 base64", ClaudeVisionClient.RequestJson(new[] { new { type = "base64", data = "AAAA" } }, new Dictionary<string, string>()));
        Assert.Equal("null", ClaudeVisionClient.RequestJson(null!, new Dictionary<string, string>()));
    }

    [Theory]
    [InlineData("low", "low")]
    [InlineData("medium", "medium")]
    [InlineData("HIGH", "high")]
    [InlineData("xhigh", "xhigh")]
    [InlineData("max", "max")]
    public async Task The_effort_asked_for_is_sent(string asked, string sent)
    {
        web.On(Messages, Json(Answer()));
        await AskAsync(Client(), asked);
        Assert.Equal(sent, (string?)Sent(0)["output_config"]!["effort"]);
    }

    [Fact]
    public async Task The_model_is_the_one_named_then_the_runs_then_the_usual_one()
    {
        web.On(Messages, Json(Answer()));
        var c = Client();
        Assert.Same(c, c.WithModel(" "));
        await AskAsync(c);
        await AskAsync(c.WithModel("claude-opus-5-6"));
        await AskAsync(c.WithModel("claude-opus-5-6"), model: "claude-haiku-5-5");
        Assert.Equal([options.Model, "claude-opus-5-6", "claude-haiku-5-5"], Enumerable.Range(0, 3).Select(n => (string)Sent(n)["model"]!));
        Assert.Equal([true, true, false], Enumerable.Range(0, 3).Select(n => Sent(n).AsObject().ContainsKey("fallbacks")));   // Haiku refuses the field
    }

    [Fact]
    public async Task Without_a_key_nothing_can_be_asked()
    {
        var bare = new ClaudeVisionClient(Options.Create(options), new ImageLoader(Options.Create(options), new InMemoryFiles { [1] = TestPhoto.Jpeg() }), NullLogger<ClaudeVisionClient>.Instance);
        Assert.Equal(ClaudeKeys.NoKeyMessage, Assert.Throws<InvalidOperationException>(() => bare.WithApiKey(" ")).Message);
        Assert.Equal(ClaudeKeys.NoKeyMessage, (await Assert.ThrowsAsync<InvalidOperationException>(() => AskAsync(bare))).Message);
        Assert.NotNull(bare.NewClient("k"));
    }

    [Fact]
    public async Task What_goes_wrong_is_said_plainly_and_logged()
    {
        async Task<Exception> Fails(Func<HttpResponseMessage> answer) { web.On(Messages, answer); return (await Record.ExceptionAsync(() => AskAsync(Client())))!; }
        Assert.Contains("key was refused", (await Fails(Error(401, "authentication_error", "invalid x-api-key"))).Message);
        Assert.IsType<VisionRequestException>(await Fails(Error(400, "invalid_request_error", "too big")));
        Assert.IsType<OperationCanceledException>(await Fails(() => throw new OperationCanceledException()), exactMatch: false);
        Assert.Equal("Cancelled.", log.Entries.Last().Error);
        Assert.IsType<VisionRefusedException>(await Fails(Json(Message("refusal"))));
        Assert.Contains("token limit", (await Fails(Json(Message("max_tokens", Text("{"))))).Message);
        Assert.Contains("empty response", (await Fails(Json(Message("end_turn", Text("null"))))).Message);
    }

    [Fact]
    public async Task A_log_that_fails_never_fails_the_request()
    {
        web.On(Messages, Json(Answer()));
        log.Broken = true;
        Assert.Equal("a tear", (await AskAsync(Client())).Value.Point);
        Assert.Equal("a tear", (await AskAsync(Client(logged: false))).Value.Point);
    }

    private static object Zoom(object input, string id = "tu_1") => new { type = "tool_use", id, name = "zoom", input };

    [Fact]
    public async Task It_can_zoom_in_before_answering()
    {
        web.On(Messages,
            Json(Message("tool_use", new { type = "thinking", thinking = "hmm", signature = "sig" }, new { type = "redacted_thinking", data = "xx" }, Text("Let me look"),
                Zoom(new { image = "match", box = new[] { 100, 100, 200, 200 }, view = "both" }), Zoom(new { image = "match", box = new[] { 0, 0, 500, 500 }, view = "natural" }, "tu_2"),
                Zoom(new { image = "match", box = new[] { 0, 0, 500, 500 }, view = "enhanced" }, "tu_3"))),
            Json(Message("tool_use", Zoom(new { image = "other", box = new[] { 0, 0, 5, 5 } }), Zoom(new { box = 3 }, "a"), Zoom(new { image = "match", box = 3 }, "b"), Zoom(new { image = "match", box = new[] { 0, 0, 5000, 5 } }, "c"),
                Zoom(new { image = "gone", box = new[] { 0, 0, 500, 500 } }, "d"), Zoom(new { image = "match", box = new[] { 0, 0, 500, 500 } }, "e"))),
            Json(Answer()));
        var r = await AskAsync(Client(), zooms: 8);
        Assert.Equal(9, r.Zooms);
        Assert.Equal(["zoom-1", "zoom-2", "zoom-3"], r.ZoomViews!.Select(v => v.Name));
        var said = Sent(2)["messages"]!.AsArray();
        Assert.Equal(["thinking", "redacted_thinking", "text", "tool_use", "tool_use", "tool_use"], said[1]!["content"]!.AsArray().Select(c => (string)c!["type"]!));
        var refused = string.Join("\n", said[4]!["content"]!.AsArray().Select(c => $"{c!["is_error"]} {c["content"]}"));
        foreach (var why in new[] { "Unknown image 'other'", "box must be [x, y, width, height] in thousandths.", "not pixels", "Could not crop", "Zoom limit reached" }) Assert.Contains(why, refused);
    }

    [Fact]
    public async Task It_is_stopped_when_it_never_stops_zooming()
    {
        web.On(Messages, Json(Message("tool_use", Zoom(new { image = "match", box = new[] { 0, 0, 500, 500 } }))));
        Assert.Contains("kept zooming", (await Assert.ThrowsAsync<InvalidOperationException>(() => AskAsync(Client(), zooms: 1))).Message);
    }

    private static IReadOnlyList<(string, IReadOnlyList<VisionPart>)> Items(params string[] ids) => [.. ids.Select(i => (i, (IReadOnlyList<VisionPart>)[VisionPart.FromText(i)]))];

    [Fact]
    public async Task A_few_requests_are_sent_side_by_side_and_one_failing_leaves_the_rest()
    {
        web.On(Messages, Json(Answer("first")), Error(400, "invalid_request_error", "photo two is bad"), Json(Answer("third")));
        var errors = new ConcurrentDictionary<string, string>();
        var progress = new ConcurrentQueue<int>();
        var c = Client();
        var r = await c.RequestManyAsync<ReportPoint>("scan", "claude-haiku-5-5", "s", Items("1", "2"), Schema, "low", (n, _) => { progress.Enqueue(n); return Task.CompletedTask; }, default, errors, id => new AiTrace(SourceImageId: int.Parse(id)));
        Assert.Equal(("first", null), (r["1"]!.Value.Point, r["2"]));
        Assert.Equal([1, 2], progress);
        Assert.Contains("photo two is bad", errors["2"]);
        Assert.Contains(log.Entries, e => e.Trace.SourceImageId == 2 && e.Error is not null);
        // Other failures, with nowhere to put them.
        web.On(Messages, Json(Message("max_tokens")));
        Assert.Null((await c.RequestManyAsync<ReportPoint>("scan", "m", "s", Items("1"), Schema, "low", null, default))["1"]);
        web.On(Messages, () => FakeWeb.Answer(new string('x', 400), HttpStatusCode.BadRequest));
        await c.RequestManyAsync<ReportPoint>("scan", "m", "s", Items("9"), Schema, "low", null, default, errors);
        Assert.InRange(errors["9"].Length, 1, 300);
        web.On(Messages, () => FakeWeb.Answer("""{"message":"cut""", HttpStatusCode.BadRequest));
        await c.RequestManyAsync<ReportPoint>("scan", "m", "s", Items("8"), Schema, "low", null, default, errors);
        Assert.Contains("cut", errors["8"]);
        Assert.Empty(await c.RequestManyAsync<ReportPoint>("scan", "m", "s", [], Schema, "low", null, default));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Many_requests_go_as_a_batch_at_half_price(bool logged)
    {
        object Batch(string status) => new
        {
            id = "batch_1", type = "message_batch", processing_status = status, request_counts = new { processing = 0, succeeded = 4, errored = 0, canceled = 0, expired = 0 },
            created_at = "2026-01-01T00:00:00Z", expires_at = "2026-01-02T00:00:00Z", ended_at = (string?)null, archived_at = (string?)null, cancel_initiated_at = (string?)null, results_url = $"https://claude.test{Batches}/batch_1/results",
        };
        string Line(string id, object result) => JsonSerializer.Serialize(new { custom_id = id, result });
        web.On(Batches, Json(Batch("in_progress"))).On($"{Batches}/batch_1", Json(Batch("in_progress")), Json(Batch("ended")))
            .On($"{Batches}/batch_1/results", string.Join("\n",
                Line("1", new { type = "succeeded", message = Answer("one") }), Line("2", new { type = "succeeded", message = Message("refusal") }),
                Line("3", new { type = "succeeded", message = Message("end_turn", Text("not json")) }), Line("4", new { type = "expired" })), type: "application/x-jsonl");
        var progress = new List<int>();
        var r = await Client(logged).RequestManyAsync<ReportPoint>("scan", "claude-haiku-5-5", "s", Items("1", "2", "3", "4"), Schema, "low",
            (n, _) => { progress.Add(n); return Task.CompletedTask; }, default, itemTrace: id => new AiTrace(RunId: int.Parse(id)));
        Assert.Equal("one", r["1"]!.Value.Point);
        Assert.Equal((null, null, null), (r["2"], r["3"], r["4"]));
        Assert.Equal([0, 0, 4], progress);
        Assert.Equal([TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5)], waits);   // never asks more often than that
        Assert.Equal(logged ? [null, "Unusable answer: refusal", "Unusable", "The batch item did not succeed."] : [], log.Entries.Select(e => e.Error?.StartsWith("Unusable answer: 'n") == true ? "Unusable" : e.Error));
        if (logged) Assert.Equal([1, 2, 3, 4], log.Entries.Select(e => e.Trace.RunId!.Value));
    }

    [Fact]
    public async Task A_very_large_batch_is_sent_in_pieces()
    {
        web.On(Batches, Json(new { id = "b", type = "message_batch", processing_status = "ended", request_counts = new { processing = 0, succeeded = 0, errored = 0, canceled = 0, expired = 0 }, created_at = "2026-01-01T00:00:00Z", expires_at = "2026-01-02T00:00:00Z" }))
            .On($"{Batches}/b/results", "", type: "application/x-jsonl");
        var big = Enumerable.Repeat(VisionPart.FromText("x"), 200).ToList();
        await ((ClaudeVisionClient)Client()).RequestBatchAsync<ReportPoint>("scan", "m", "s", [("1", big), ("2", big), ("3", big)], Schema, "low", null, default);
        Assert.Equal(3, web.Requests.Count(r => r.Path.StartsWith($"{Batches}?") || r.Path == Batches));
    }
}
