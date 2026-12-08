using System.Text.Json;
using Anthropic;
using Anthropic.Models.Beta.Messages;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Wornprint.Core.Vision;

/// <summary>
/// One piece of a request: text, an image file, or a full-resolution crop of an image file (<c>CropBox</c> in
/// thousandths). <c>CacheAfter</c> puts a prompt-cache breakpoint after it.
/// </summary>
public sealed record VisionPart(string? Text = null, string? ImagePath = null, bool CacheAfter = false, int[]? CropBox = null, bool Enhanced = false, int MinLongEdge = 1400, int? MaxLongEdge = null)
{
    public static VisionPart FromText(string text, bool cacheAfter = false) => new(Text: text, CacheAfter: cacheAfter);
    /// <param name="maxLongEdge">Shrink a whole photo to at most this long edge (null = <see cref="ClaudeOptions.MaxImageEdge"/>).</param>
    public static VisionPart FromImage(string path, bool cacheAfter = false, int? maxLongEdge = null) => new(ImagePath: path, CacheAfter: cacheAfter, MaxLongEdge: maxLongEdge);
    public static VisionPart FromCrop(string path, int[] box, bool cacheAfter = false, bool enhanced = false, int minLongEdge = 1400) =>
        new(ImagePath: path, CacheAfter: cacheAfter, CropBox: box, Enhanced: enhanced, MinLongEdge: minLongEdge);
}

public sealed record VisionResult<T>(T Value, long InputTokens, long OutputTokens, int Zooms = 0, decimal CostUsd = 0);

public class VisionRefusedException(string message) : Exception(message);

/// <summary>
/// Thin wrapper over the Claude Messages API for "images in, schema-validated JSON out".
/// Every stage of the pipeline goes through here so logging, caching and error handling are in one place.
///
/// Requests can offer a <c>zoom</c> tool over named images. The model calls it to see any region of a photo at full
/// resolution - essential for fine detail such as tonal fabric patterns, creases and mud - and this client runs the
/// loop (crop, return the close-up, continue) until the model gives its final structured answer.
/// </summary>
public class ClaudeVisionClient
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    // One Anthropic client per API key, shared by every request made with that key (each company has its own key).
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, AnthropicClient> Clients = new();

    /// <summary>
    /// The message shown when there is no key to use. The key belongs to the company (Company Settings), not to the
    /// app's configuration.
    /// </summary>
    public const string NoKeyMessage =
        "This company has no Claude API key yet. An owner or admin can add one under Company Settings > AI.";

    private readonly AnthropicClient? _client;
    private readonly ClaudeOptions _options;
    private readonly ImageLoader _images;
    private readonly ILogger<ClaudeVisionClient> _log;

    public ClaudeVisionClient(IOptions<ClaudeOptions> options, ImageLoader images, ILogger<ClaudeVisionClient> log)
    {
        _options = options.Value;
        _images = images;
        _log = log;
    }

    private ClaudeVisionClient(ClaudeVisionClient shared, AnthropicClient client)
    {
        _options = shared._options;
        _images = shared._images;
        _log = shared._log;
        _client = client;
    }

    /// <summary>
    /// This client, sending its requests with the given API key (a company's own key). The client registered in DI
    /// has no key of its own, so every request goes through one of these.
    /// </summary>
    public ClaudeVisionClient WithApiKey(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException(NoKeyMessage);
        // Runs send many requests at once (scans and comparisons overlap), so a burst can meet the account's rate
        // limit; the client waits and retries those (and overloaded / server errors) a few more times than its default 2.
        var client = Clients.GetOrAdd(apiKey.Trim(), k => new AnthropicClient { ApiKey = k, MaxRetries = 4 });
        return new ClaudeVisionClient(this, client);
    }

    private AnthropicClient Client => _client ?? throw new InvalidOperationException(NoKeyMessage);

    public Task<VisionResult<T>> RequestAsync<T>(
        string stage, string system, IReadOnlyList<VisionPart> parts, string schemaJson, string effort, CancellationToken ct) =>
        RequestAsync<T>(stage, system, parts, schemaJson, effort, zoomable: null, maxZooms: 0, ct);

    /// <summary>
    /// Many independent requests on a given model. Small jobs run straight away in parallel; jobs of at least
    /// <see cref="ClaudeOptions.BatchMinItems"/> go through the Batch API (half price, but queued for minutes to
    /// hours). The cheap model is most of the saving; the batch discount only pays for itself on large jobs.
    /// </summary>
    public async Task<Dictionary<string, VisionResult<T>?>> RequestManyAsync<T>(
        string stage, string model, string system, IReadOnlyList<(string Id, IReadOnlyList<VisionPart> Parts)> items,
        string schemaJson, string effort, Func<int, int, Task>? progress, CancellationToken ct,
        System.Collections.Concurrent.ConcurrentDictionary<string, string>? errors = null)
    {
        if (items.Count >= _options.BatchMinItems)
            return await RequestBatchAsync<T>(stage, model, system, items, schemaJson, effort, progress, ct);

        var results = new System.Collections.Concurrent.ConcurrentDictionary<string, VisionResult<T>?>();
        var done = 0;
        async ValueTask One((string Id, IReadOnlyList<VisionPart> Parts) item, CancellationToken token)
        {
            try { results[item.Id] = await RequestAsync<T>(stage, system, item.Parts, schemaJson, effort, null, 0, token, model); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogWarning(ex, "Claude {Stage}: item {Id} failed", stage, item.Id);
                results[item.Id] = null;
                if (errors is not null) errors[item.Id] = ex is Anthropic.Exceptions.AnthropicApiException api ? ExtractMessage(api.Message) : ex.Message;
            }
            var n = Interlocked.Increment(ref done);
            if (progress is not null) await progress(n, items.Count);
        }
        // First on its own so it writes the shared prompt cache, then the rest in parallel.
        if (items.Count > 0) await One(items[0], ct);
        await Parallel.ForEachAsync(items.Skip(1), new ParallelOptions { MaxDegreeOfParallelism = _options.MaxParallelRequests * 2, CancellationToken = ct }, One);
        return new Dictionary<string, VisionResult<T>?>(results);
    }

    /// <param name="zoomable">Images the model may zoom into, by the name it uses (e.g. "match", "ref1").</param>
    /// <param name="maxZooms">Cap on zoom calls for this request, to bound cost.</param>
    public async Task<VisionResult<T>> RequestAsync<T>(
        string stage, string system, IReadOnlyList<VisionPart> parts, string schemaJson, string effort,
        IReadOnlyDictionary<string, string>? zoomable, int maxZooms, CancellationToken ct, string? model = null)
    {
        model ??= _options.Model;
        // Fallbacks are only offered on Opus/Sonnet; Haiku has none.
        var fallbacks = !model.Contains("haiku", StringComparison.OrdinalIgnoreCase);
        var messages = new List<BetaMessageParam> { new BetaUserMessageParam { Content = BuildContent(parts) } };
        var tools = zoomable is { Count: > 0 } && maxZooms > 0 ? new List<BetaToolUnion> { ZoomTool(zoomable.Keys) } : null;

        long input = 0, output = 0;
        decimal cost = 0;
        var zooms = 0;
        for (var turn = 0; ; turn++)
        {
            var system_ = new List<BetaTextBlockParam> { new() { Text = system, CacheControl = new BetaCacheControlEphemeral() } };
            var output_ = new BetaOutputConfig
            {
                Effort = ParseEffort(effort),
                Format = new BetaJsonOutputFormat { Schema = ParseSchema(schemaJson) },
            };
            // Multi-turn zoom loops resend the conversation each turn; caching the growing tail keeps that cheap.
            var tailCache = tools is null ? null : new BetaCacheControlEphemeral();
            // Server-side fallback (a declined request is re-served on a fallback model) exists only for Opus/Sonnet.
            // The field must be left out entirely otherwise: even an empty value is rejected ("Extra inputs are not
            // permitted"), which is what made every Haiku scan fail.
            var request = fallbacks
                ? new MessageCreateParams
                {
                    Model = model, MaxTokens = 32000, System = system_, Thinking = new BetaThinkingConfigAdaptive(),
                    OutputConfig = output_, Tools = tools, CacheControl = tailCache, Messages = messages,
                    Betas = ["server-side-fallback-2026-07-01"],
                    Fallbacks = new BetaFallbacksParam(new Default()),
                }
                : new MessageCreateParams
                {
                    Model = model, MaxTokens = 32000, System = system_, Thinking = new BetaThinkingConfigAdaptive(),
                    OutputConfig = output_, Tools = tools, CacheControl = tailCache, Messages = messages,
                };

            var response = await SendAsync(stage, request, ct);
            var usage = response.Usage;
            input += usage.InputTokens + (usage.CacheReadInputTokens ?? 0) + (usage.CacheCreationInputTokens ?? 0);
            output += usage.OutputTokens;
            cost += Pricing.Cost(model, usage.InputTokens, usage.CacheReadInputTokens ?? 0, usage.CacheCreationInputTokens ?? 0, usage.OutputTokens, batch: false);

            // The SDK's enum wrapper prints as a JSON string ("\"tool_use\""), so strip the quotes before comparing.
            var stop = response.StopReason?.ToString()?.Trim('"');
            if (stop == "refusal")
                throw new VisionRefusedException($"{stage}: the model declined this request ({response.StopDetails?.Explanation}).");
            if (stop == "max_tokens")
                throw new InvalidOperationException($"{stage}: response was cut off at the token limit.");

            if (stop == "tool_use" && tools is not null)
            {
                // Echo the assistant turn unchanged (thinking blocks included - the API requires it), then answer
                // every tool call with a close-up.
                var assistant = new List<BetaContentBlockParam>();
                var results = new List<BetaContentBlockParam>();
                foreach (var block in response.Content)
                {
                    if (block.TryPickText(out var t)) assistant.Add(new BetaTextBlockParam { Text = t.Text });
                    else if (block.TryPickThinking(out var th)) assistant.Add(new BetaThinkingBlockParam { Thinking = th.Thinking, Signature = th.Signature });
                    else if (block.TryPickRedactedThinking(out var rt)) assistant.Add(new BetaRedactedThinkingBlockParam { Data = rt.Data });
                    else if (block.TryPickToolUse(out var tu))
                    {
                        assistant.Add(new BetaToolUseBlockParam { ID = tu.ID, Name = tu.Name, Input = tu.Input });
                        zooms++;
                        results.Add(Zoom(tu, zoomable!, zooms > maxZooms));
                    }
                }
                messages.Add(new BetaAssistantMessageParam { Content = assistant });
                messages.Add(new BetaUserMessageParam { Content = results });
                if (turn > maxZooms + 3)
                    throw new InvalidOperationException($"{stage}: the model kept zooming without answering.");
                continue;
            }

            var text = string.Concat(response.Content.Select(b => b.TryPickText(out var t) ? t.Text : ""));
            var value = JsonSerializer.Deserialize<T>(text, Json)
                ?? throw new InvalidOperationException($"{stage}: empty response.");
            if (zooms > 0) _log.LogInformation("Claude {Stage}: answered after {Zooms} zoom(s)", stage, zooms);
            return new VisionResult<T>(value, input, output, zooms, cost);
        }
    }

    private async Task<BetaMessage> SendAsync(string stage, MessageCreateParams request, CancellationToken ct)
    {
        var started = DateTime.UtcNow;
        BetaMessage response;
        try
        {
            response = await Client.Beta.Messages.Create(request, ct);
        }
        catch (Anthropic.Exceptions.AnthropicUnauthorizedException)
        {
            throw new InvalidOperationException(
                "The company's Claude API key was refused. An owner or admin can check or replace it under Company Settings > AI.");
        }
        var usage = response.Usage;
        _log.LogInformation(
            "Claude {Stage}: {Ms} ms, in {In} (cache read {CacheRead}, write {CacheWrite}), out {Out}, stop {Stop}",
            stage, (int)(DateTime.UtcNow - started).TotalMilliseconds, usage.InputTokens,
            usage.CacheReadInputTokens, usage.CacheCreationInputTokens, usage.OutputTokens, response.StopReason);
        return response;
    }

    private List<BetaContentBlockParam> BuildContent(IReadOnlyList<VisionPart> parts)
    {
        var content = new List<BetaContentBlockParam>();
        foreach (var part in parts)
        {
            BetaCacheControlEphemeral? cache = part.CacheAfter ? new BetaCacheControlEphemeral() : null;
            if (part.ImagePath is not null)
            {
                var img = part.CropBox is { } box ? _images.Crop(part.ImagePath, box, part.Enhanced, part.MinLongEdge) : _images.Load(part.ImagePath, part.MaxLongEdge);
                content.Add(new BetaImageBlockParam
                {
                    Source = new BetaBase64ImageSource { Data = img.Base64, MediaType = img.MediaType },
                    CacheControl = cache,
                });
            }
            else
            {
                content.Add(new BetaTextBlockParam { Text = part.Text ?? "", CacheControl = cache });
            }
        }
        return content;
    }

    // ---- batches (economy mode) -------------------------------------------------------------------------

    /// <summary>
    /// Sends many single-shot requests through the Message Batches API: half price, results within minutes to
    /// hours. No zoom tool (batch requests can't loop), so callers supply any close-ups up front. Large jobs are
    /// split into several batches to stay under the API's size limit. Failed items come back as null.
    /// </summary>
    public async Task<Dictionary<string, VisionResult<T>?>> RequestBatchAsync<T>(
        string stage, string model, string system, IReadOnlyList<(string Id, IReadOnlyList<VisionPart> Parts)> items,
        string schemaJson, string effort, Func<int, int, Task>? progress, CancellationToken ct)
    {
        var results = new Dictionary<string, VisionResult<T>?>();
        const long maxBatchBytes = 150_000_000;   // API limit is 256 MB per batch; leave headroom
        var chunk = new List<Anthropic.Models.Beta.Messages.Batches.Request>();
        long chunkBytes = 0;

        foreach (var (id, parts) in items)
        {
            var content = BuildContent(parts);
            var size = parts.Count * 400_000L;   // rough upper bound per image part, base64
            if (chunk.Count > 0 && chunkBytes + size > maxBatchBytes)
            {
                await RunBatchAsync(stage, model, chunk, results, items.Count, progress, ct);
                chunk = []; chunkBytes = 0;
            }
            chunk.Add(new Anthropic.Models.Beta.Messages.Batches.Request
            {
                CustomID = id,
                Params = new Anthropic.Models.Beta.Messages.Batches.Params
                {
                    Model = model,
                    MaxTokens = 16000,
                    System = new List<BetaTextBlockParam> { new() { Text = system, CacheControl = new BetaCacheControlEphemeral() } },
                    Thinking = new BetaThinkingConfigAdaptive(),
                    OutputConfig = new BetaOutputConfig
                    {
                        Effort = ParseEffort(effort),
                        Format = new BetaJsonOutputFormat { Schema = ParseSchema(schemaJson) },
                    },
                    Messages = [new BetaUserMessageParam { Content = content }],
                },
            });
            chunkBytes += size;
        }
        if (chunk.Count > 0) await RunBatchAsync(stage, model, chunk, results, items.Count, progress, ct);
        return results;
    }

    private async Task RunBatchAsync<T>(string stage, string model, List<Anthropic.Models.Beta.Messages.Batches.Request> requests,
        Dictionary<string, VisionResult<T>?> results, int total, Func<int, int, Task>? progress, CancellationToken ct)
    {
        var batch = await Client.Beta.Messages.Batches.Create(
            new Anthropic.Models.Beta.Messages.Batches.BatchCreateParams { Requests = requests }, ct);
        _log.LogInformation("Claude {Stage}: batch {Batch} submitted with {Count} requests on {Model}", stage, batch.ID, requests.Count, model);

        while (batch.ProcessingStatus.ToString().Trim('"') != "ended")
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(5, _options.BatchPollSeconds)), ct);
            batch = await Client.Beta.Messages.Batches.Retrieve(batch.ID, cancellationToken: ct);
            if (progress is not null) await progress(results.Count, total);
        }

        await foreach (var item in Client.Beta.Messages.Batches.ResultsStreaming(batch.ID, cancellationToken: ct))
        {
            if (item.Result.TryPickSucceeded(out var ok))
            {
                var msg = ok.Message;
                var stop = msg.StopReason?.ToString()?.Trim('"');
                var text = string.Concat(msg.Content.Select(b => b.TryPickText(out var t) ? t.Text : ""));
                var u = msg.Usage;
                try
                {
                    if (stop is "refusal" or "max_tokens") throw new InvalidOperationException(stop);
                    var value = JsonSerializer.Deserialize<T>(text, Json) ?? throw new InvalidOperationException("empty");
                    results[item.CustomID] = new VisionResult<T>(value,
                        u.InputTokens + (u.CacheReadInputTokens ?? 0) + (u.CacheCreationInputTokens ?? 0), u.OutputTokens, 0,
                        Pricing.Cost(model, u.InputTokens, u.CacheReadInputTokens ?? 0, u.CacheCreationInputTokens ?? 0, u.OutputTokens, batch: true));
                }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException)
                {
                    _log.LogWarning("Claude {Stage}: batch item {Id} unusable ({Reason})", stage, item.CustomID, ex.Message);
                    results[item.CustomID] = null;
                }
            }
            else
            {
                _log.LogWarning("Claude {Stage}: batch item {Id} did not succeed", stage, item.CustomID);
                results[item.CustomID] = null;
            }
        }
        if (progress is not null) await progress(results.Count, total);
    }

    // ---- zoom tool ---------------------------------------------------------------------------------------

    private static BetaTool ZoomTool(IEnumerable<string> imageNames) => new()
    {
        Name = "zoom",
        Description =
            "See part of one of the photos at full resolution. Use it whenever fine detail matters: the tonal or " +
            "sublimated fabric pattern and exactly where its shapes fall against sponsor letters, logos, the crest and " +
            "seams; creases and fold lines; mud, grass or other marks; stitching; heat-press flaws in lettering. " +
            "box is [x, y, width, height] in THOUSANDTHS of that photo's width and height from its top-left corner " +
            "(not pixels; [0,0,1000,1000] is the whole photo). Smaller boxes give a closer look; aim for boxes " +
            "between about 80 and 400 wide. Zoom into the matching region of the other photo too, so you compare " +
            "like with like.",
        InputSchema = new()
        {
            Properties = new Dictionary<string, JsonElement>
            {
                ["image"] = JsonSerializer.SerializeToElement(new { type = "string", @enum = imageNames.ToArray(), description = "Which photo to zoom into." }),
                ["box"] = JsonSerializer.SerializeToElement(new { type = "array", items = new { type = "integer" }, minItems = 4, maxItems = 4, description = "[x, y, width, height] in thousandths." }),
                ["view"] = JsonSerializer.SerializeToElement(new
                {
                    type = "string", @enum = new[] { "enhanced", "natural", "both" },
                    description = "enhanced = pattern-enhanced (tonal fabric pattern); natural = true colour (creases, mud, stains, print flaws); both = one of each. Defaults to both.",
                }),
                ["reason"] = JsonSerializer.SerializeToElement(new { type = "string", description = "What you want to check, in a few words." }),
            },
            Required = ["image", "box"],
        },
    };

    private BetaToolResultBlockParam Zoom(BetaToolUseBlock call, IReadOnlyDictionary<string, string> zoomable, bool overLimit)
    {
        BetaToolResultBlockParam Error(string message) => new() { ToolUseID = call.ID, Content = message, IsError = true };

        if (overLimit)
            return Error("Zoom limit reached for this check. Give your final answer now using what you have seen.");
        try
        {
            var name = call.Input.TryGetValue("image", out var n) ? n.GetString() ?? "" : "";
            if (!zoomable.TryGetValue(name, out var path))
                return Error($"Unknown image '{name}'. Use one of: {string.Join(", ", zoomable.Keys)}.");
            if (!call.Input.TryGetValue("box", out var b) || b.ValueKind != JsonValueKind.Array)
                return Error("box must be [x, y, width, height] in thousandths.");
            var box = b.EnumerateArray().Select(e => (int)Math.Round(e.GetDouble())).ToArray();
            if (!Boxes.InRange(box))
                return Error("box must be [x, y, width, height] in thousandths of the photo (0-1000), not pixels.");

            // Natural colour and/or pattern-enhanced (fine detail amplified, folds and shading removed so a faint
            // tonal fabric pattern becomes visible). Each view is a full image's worth of tokens, so the model picks
            // the one it needs; anything unrecognised gets both, as before.
            var view = call.Input.TryGetValue("view", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            var (natural, enhancedView) = ZoomViews(view);
            var content = new List<Block>();
            var where = $"Close-up of {name}, box [{string.Join(", ", box)}], at full resolution";
            if (natural)
            {
                var img = _images.Crop(path, box, enhance: false);
                content.Add(new BetaTextBlockParam { Text = $"{where} ({img.Width}x{img.Height} px). Natural colour:" });
                content.Add(new BetaImageBlockParam { Source = new BetaBase64ImageSource { Data = img.Base64, MediaType = img.MediaType } });
            }
            if (enhancedView)
            {
                var enhanced = _images.Crop(path, box, enhance: true);
                content.Add(new BetaTextBlockParam { Text = natural
                    ? "Same region, pattern-enhanced (greyscale, fine detail amplified, broad shading removed):"
                    : $"{where} ({enhanced.Width}x{enhanced.Height} px), pattern-enhanced (greyscale, fine detail amplified, broad shading removed):" });
                content.Add(new BetaImageBlockParam { Source = new BetaBase64ImageSource { Data = enhanced.Base64, MediaType = enhanced.MediaType } });
            }
            return new BetaToolResultBlockParam { ToolUseID = call.ID, Content = content };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "Zoom failed");
            return Error("Could not crop that region: " + ex.Message);
        }
    }

    /// <summary>Which versions of a zoomed region to return for the model's "view" choice (natural, enhanced).</summary>
    internal static (bool Natural, bool Enhanced) ZoomViews(string? view) => view?.ToLowerInvariant() switch
    {
        "natural" => (true, false),
        "enhanced" => (false, true),
        _ => (true, true),
    };

    /// <summary>Pulls the human-readable "message" out of an API error body, if there is one.</summary>
    private static string ExtractMessage(string raw)
    {
        var i = raw.IndexOf("\"message\":\"", StringComparison.Ordinal);
        if (i < 0) return raw.Length > 300 ? raw[..300] : raw;
        i += 11;
        var j = raw.IndexOf('"', i);
        return j > i ? raw[i..j] : raw[i..];
    }

    private static Effort ParseEffort(string effort) => effort.ToLowerInvariant() switch
    {
        "low" => Effort.Low,
        "medium" => Effort.Medium,
        "xhigh" => Effort.Xhigh,
        "max" => Effort.Max,
        _ => Effort.High,
    };

    private static Dictionary<string, JsonElement> ParseSchema(string schemaJson) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(schemaJson)!;
}
