namespace Veriworn.Services.Vision;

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
