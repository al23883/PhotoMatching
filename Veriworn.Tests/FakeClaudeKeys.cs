using Veriworn.Services.Interfaces;

namespace Veriworn.Tests;

/// <summary>Claude keys for tests: "encrypts" by adding a prefix, and never makes a request.</summary>
public sealed class FakeClaudeKeys : IClaudeKeys
{
    public (string Protected, string Hint) Protect(string apiKey) => ($"protected:{apiKey}", apiKey[^4..]);
    public Task<string?> ForCompanyAsync(int companyId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<bool> HasKeyAsync(int companyId, CancellationToken ct = default) => throw new NotSupportedException();
    public Task<IClaudeVisionClient> VisionForCompanyAsync(int companyId, CancellationToken ct = default) => throw new NotSupportedException();
}
