using System.Collections.Concurrent;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Vision;

namespace Veriworn.Tests.Support;

/// <summary>Keeps the AI log in memory; <see cref="Broken"/> makes writing to it fail.</summary>
public sealed class FakeCallLog : IAiCallLog
{
    public ConcurrentQueue<AiCallEntry> Entries { get; } = new();
    public bool Broken { get; set; }

    public Task WriteAsync(AiCallEntry entry, CancellationToken ct)
    {
        if (Broken) throw new InvalidOperationException("no database");
        Entries.Enqueue(entry);
        return Task.CompletedTask;
    }
}
