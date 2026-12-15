namespace Wornprint.Core.Vision;

/// <summary>Where AI round trips are recorded. Failing to record one never fails the request itself.</summary>
public interface IAiCallLog
{
    Task WriteAsync(AiCallEntry entry, CancellationToken ct);
}
