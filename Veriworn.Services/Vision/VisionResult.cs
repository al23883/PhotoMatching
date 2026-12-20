using Veriworn.Services.Imaging;

namespace Veriworn.Services.Vision;

/// <param name="CallId">The AI log's id for this request (<see cref="AiCallEntry.CallId"/>), to link a saved result to it.</param>
/// <param name="ZoomViews">The close-ups the zoom tool showed, by view name ("zoom-1", ...), so boxes given in them can be mapped back.</param>
public sealed record VisionResult<T>(T Value, long InputTokens, long OutputTokens, int Zooms = 0, decimal CostUsd = 0, Guid CallId = default,
    IReadOnlyList<ZoomView>? ZoomViews = null);
