using System.Collections.Concurrent;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// Sends images and instructions to the AI and gets schema-validated answers back. Implemented by Veriworn.Claude, so
/// the services never depend on the Anthropic SDK.
/// </summary>
public interface IClaudeVisionClient
{
    /// <summary>This client, using the given main model (the one chosen for a run) wherever no model is named.</summary>
    IClaudeVisionClient WithModel(string? model);

    /// <summary>This client, sending its requests with the given API key (a company's own key).</summary>
    IClaudeVisionClient WithApiKey(string apiKey);

    Task<VisionResult<T>> RequestAsync<T>(
        string stage, string system, IReadOnlyList<VisionPart> parts, string schemaJson, string effort, CancellationToken ct);

    /// <param name="zoomable">Images the model may zoom into, by the name it uses (e.g. "match", "ref1").</param>
    /// <param name="maxZooms">Cap on zoom calls for this request, to bound cost.</param>
    Task<VisionResult<T>> RequestAsync<T>(
        string stage, string system, IReadOnlyList<VisionPart> parts, string schemaJson, string effort,
        IReadOnlyDictionary<string, int>? zoomable, int maxZooms, CancellationToken ct, string? model = null);

    /// <summary>Many independent requests on a given model: in parallel, or as a batch for large jobs.</summary>
    /// <param name="itemTrace">What each item is about (by its id), for the AI log; laid over the current trace.</param>
    Task<Dictionary<string, VisionResult<T>?>> RequestManyAsync<T>(
        string stage, string model, string system, IReadOnlyList<(string Id, IReadOnlyList<VisionPart> Parts)> items,
        string schemaJson, string effort, Func<int, int, Task>? progress, CancellationToken ct,
        ConcurrentDictionary<string, string>? errors = null, Func<string, AiTrace?>? itemTrace = null);
}
