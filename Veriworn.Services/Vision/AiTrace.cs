namespace Veriworn.Services.Vision;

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
