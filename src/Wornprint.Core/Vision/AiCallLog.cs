namespace Wornprint.Core.Vision;

/// <summary>
/// What an AI request is about: the shirt, run, photo, sighting or comparison it was made for. Each AI log row is
/// stamped with the trace current when the request was sent, so it can be followed back to the result it produced.
/// </summary>
public sealed record AiTrace(
    int? CompanyId = null, int? ShirtId = null, int? RunId = null,
    int? SourceImageId = null, int? SightingId = null, int? ComparisonId = null)
{
    /// <summary>This trace with every value <paramref name="over"/> sets laid over it.</summary>
    public AiTrace With(AiTrace? over) => over is null ? this : new(
        over.CompanyId ?? CompanyId, over.ShirtId ?? ShirtId, over.RunId ?? RunId,
        over.SourceImageId ?? SourceImageId, over.SightingId ?? SightingId, over.ComparisonId ?? ComparisonId);
}

/// <summary>
/// The trace for AI requests made from here on in this async flow (it follows awaits and the tasks started from
/// it). Callers open one around their work, e.g. <c>using var _ = AiTraceScope.Begin(new(RunId: run.Id));</c>;
/// values set by an outer scope are kept unless the inner one replaces them.
/// </summary>
public static class AiTraceScope
{
    private static readonly AsyncLocal<AiTrace?> Value = new();

    public static AiTrace Current => Value.Value ?? new AiTrace();

    public static IDisposable Begin(AiTrace trace)
    {
        var previous = Value.Value;
        Value.Value = Current.With(trace);
        return new Restore(previous);
    }

    private sealed class Restore(AiTrace? previous) : IDisposable
    {
        public void Dispose() => Value.Value = previous;
    }
}

/// <summary>
/// One round trip to the AI: the request as sent (with each image's bytes replaced by a note of which file and
/// crop it was) and the response as received. A request with zoom turns is several entries sharing a
/// <see cref="CallId"/>, numbered by <see cref="Turn"/>.
/// </summary>
public sealed record AiCallEntry
{
    public required Guid CallId { get; init; }
    public int Turn { get; init; }
    public required string Stage { get; init; }
    public required string Model { get; init; }
    /// <summary>"message" (sent straight away) or "batch" (Message Batches API).</summary>
    public required string Kind { get; init; }
    /// <summary>The item's id within a batch or a set of parallel requests (e.g. the source image id).</summary>
    public string? ItemId { get; init; }
    public string? BatchId { get; init; }
    /// <summary>The API's id for the response message.</summary>
    public string? MessageId { get; init; }
    public required AiTrace Trace { get; init; }
    public DateTime StartedUtc { get; init; }
    public int DurationMs { get; init; }
    public required string RequestJson { get; init; }
    public string? ResponseJson { get; init; }
    public string? StopReason { get; init; }
    public long InputTokens { get; init; }
    public long CacheReadTokens { get; init; }
    public long CacheWriteTokens { get; init; }
    public long OutputTokens { get; init; }
    public decimal CostUsd { get; init; }
    /// <summary>Why the request failed or its answer couldn't be used, if it did.</summary>
    public string? Error { get; init; }
}

/// <summary>Where AI round trips are recorded. Failing to record one never fails the request itself.</summary>
public interface IAiCallLog
{
    Task WriteAsync(AiCallEntry entry, CancellationToken ct);
}
