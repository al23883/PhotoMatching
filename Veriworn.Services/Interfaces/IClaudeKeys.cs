namespace Veriworn.Services.Interfaces;

/// <summary>Each company's Claude API key: encrypting it for storage, and making requests with it.</summary>
public interface IClaudeKeys
{
    /// <summary>Encrypts a key for storing, and the short hint shown in Company Settings.</summary>
    (string Protected, string Hint) Protect(string apiKey);

    /// <summary>The company's key, or null if it has none (or it can no longer be decrypted).</summary>
    Task<string?> ForCompanyAsync(int companyId, CancellationToken ct = default);

    /// <summary>True if the company has a usable key.</summary>
    Task<bool> HasKeyAsync(int companyId, CancellationToken ct = default);

    /// <summary>The vision client, sending requests with the company's key. Throws with a clear message when there is no usable key.</summary>
    Task<IClaudeVisionClient> VisionForCompanyAsync(int companyId, CancellationToken ct = default);
}
