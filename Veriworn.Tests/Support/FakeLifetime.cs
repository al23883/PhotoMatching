using Microsoft.Extensions.Hosting;

namespace Veriworn.Tests.Support;

/// <summary>An app that is running, until told to stop.</summary>
public sealed class FakeLifetime : IHostApplicationLifetime, IDisposable
{
    private readonly CancellationTokenSource stopping = new();
    public CancellationToken ApplicationStarted => default;
    public CancellationToken ApplicationStopping => stopping.Token;
    public CancellationToken ApplicationStopped => default;
    public void StopApplication() => stopping.Cancel();
    public void Dispose() => stopping.Dispose();
}
