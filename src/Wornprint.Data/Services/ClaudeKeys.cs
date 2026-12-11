using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Vision;

namespace Wornprint.Data.Services;

/// <summary>
/// Each company's Claude API key. Keys are stored encrypted (ASP.NET Core Data Protection) on the company, never
/// in the app's configuration, and every AI request for a company's shirts and reports is sent with that company's key.
/// </summary>
public class ClaudeKeys(WornprintDbContext db, IDataProtectionProvider protection, ClaudeVisionClient vision)
{
    private readonly IDataProtector _protector = protection.CreateProtector("Wornprint.Company.ClaudeApiKey.v1");

    /// <summary>Encrypts a key for storing, and the short hint shown in Company Settings (e.g. "…xAAA").</summary>
    public (string Protected, string Hint) Protect(string apiKey)
    {
        var key = apiKey.Trim();
        return (_protector.Protect(key), $"…{key[^Math.Min(4, key.Length)..]}");
    }

    /// <summary>The company's key, or null if it has none (or it can no longer be decrypted, e.g. on a new server).</summary>
    public async Task<string?> ForCompanyAsync(int companyId, CancellationToken ct = default)
    {
        var stored = await db.Companies.Where(c => c.Id == companyId).Select(c => c.ClaudeApiKeyProtected).FirstOrDefaultAsync(ct);
        if (string.IsNullOrEmpty(stored)) return null;
        try { return _protector.Unprotect(stored); }
        catch (CryptographicException) { return null; }
    }

    /// <summary>True if the company has a usable key.</summary>
    public async Task<bool> HasKeyAsync(int companyId, CancellationToken ct = default) =>
        !string.IsNullOrEmpty(await ForCompanyAsync(companyId, ct));

    /// <summary>The vision client, sending requests with the company's key. Throws with a clear message when it has none,
    /// or when a key is saved but can't be decrypted here (it was saved under different encryption keys).</summary>
    public async Task<ClaudeVisionClient> VisionForCompanyAsync(int companyId, CancellationToken ct = default)
    {
        var key = await ForCompanyAsync(companyId, ct);
        if (key is not null) return vision.WithApiKey(key);
        var saved = await db.Companies.AnyAsync(c => c.Id == companyId && c.ClaudeApiKeyProtected != null, ct);
        throw new InvalidOperationException(saved ? UnreadableKeyMessage : ClaudeVisionClient.NoKeyMessage);
    }

    public const string UnreadableKeyMessage =
        "This company's Claude API key is saved but can't be read by this server (it was saved under different encryption keys). " +
        "An owner or admin can enter it again under Company Settings > AI.";
}
