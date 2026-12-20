namespace Veriworn.Services.Vision;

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
