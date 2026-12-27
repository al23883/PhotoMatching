using System.Collections.Concurrent;
using System.Text.Json;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Vision;

namespace Veriworn.Tests.Support;

/// <summary>Stands in for Claude: each stage ("scan", "compare", ...) answers with whatever the test sets for it, and nothing leaves the machine.</summary>
public sealed class FakeVision : IClaudeVisionClient
{
    /// <summary>What a stage answers: given the request's parts, the answer as an object, or an exception to throw.</summary>
    public ConcurrentDictionary<string, Func<IReadOnlyList<VisionPart>, object?>> Answers { get; } = new();

    public ConcurrentQueue<(string Stage, string? Model)> Requests { get; } = new();
    public string? ApiKey { get; private set; }
    private string? main;

    public IClaudeVisionClient WithModel(string? model) { main = model; return this; }
    public IClaudeVisionClient WithApiKey(string apiKey) { ApiKey = apiKey; return this; }

    public Task<VisionResult<T>> RequestAsync<T>(string stage, string system, IReadOnlyList<VisionPart> parts, string schemaJson, string effort, CancellationToken ct) =>
        RequestAsync<T>(stage, system, parts, schemaJson, effort, null, 0, ct);

    public Task<VisionResult<T>> RequestAsync<T>(string stage, string system, IReadOnlyList<VisionPart> parts, string schemaJson, string effort,
        IReadOnlyDictionary<string, int>? zoomable, int maxZooms, CancellationToken ct, string? model = null)
    {
        ct.ThrowIfCancellationRequested();
        Requests.Enqueue((stage, model ?? main));
        return Task.FromResult(Answer<T>(stage, parts));
    }

    public async Task<Dictionary<string, VisionResult<T>?>> RequestManyAsync<T>(string stage, string model, string system,
        IReadOnlyList<(string Id, IReadOnlyList<VisionPart> Parts)> items, string schemaJson, string effort, Func<int, int, Task>? progress, CancellationToken ct,
        ConcurrentDictionary<string, string>? errors = null, Func<string, AiTrace?>? itemTrace = null)
    {
        var results = new Dictionary<string, VisionResult<T>?>();
        foreach (var (id, parts) in items)
        {
            ct.ThrowIfCancellationRequested();
            Requests.Enqueue((stage, model));
            itemTrace?.Invoke(id);
            try { results[id] = Answer<T>(stage, parts); }
            catch (VisionRequestException ex) { results[id] = null; if (errors is not null) errors[id] = ex.Message; }
            if (progress is not null) await progress(results.Count, items.Count);
        }
        return results;
    }

    private VisionResult<T> Answer<T>(string stage, IReadOnlyList<VisionPart> parts)
    {
        if (!Answers.TryGetValue(stage, out var answer)) throw new VisionRequestException($"No answer set for {stage}.", new InvalidOperationException());
        var value = answer(parts);
        if (value is Exception ex) throw ex;
        // Through JSON, as a real answer comes.
        var typed = value is T t ? t : JsonSerializer.Deserialize<T>(value as string ?? JsonSerializer.Serialize(value, JsonSerializerOptions.Web), JsonSerializerOptions.Web)!;
        return new VisionResult<T>(typed, 100, 10, 0, 0.01m, Guid.NewGuid());
    }
}
