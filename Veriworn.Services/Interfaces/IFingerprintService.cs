namespace Veriworn.Services.Interfaces;

/// <summary>Studies the reference photos of a shirt and records its identifying features.</summary>
public interface IFingerprintService
{
    /// <param name="model">The main model chosen for the run that needs the fingerprint; null = the configured default.</param>
    Task<(long In, long Out)> BuildAsync(int shirtId, CancellationToken ct, string? model = null);
}
