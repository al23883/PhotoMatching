using System.Collections.Concurrent;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Vision;

/// <summary>
/// Each company's Claude API key. Keys are stored encrypted (ASP.NET Core Data Protection) on the company, never
/// in the app's configuration, and every AI request for a company's shirts and reports is sent with that company's key.
/// </summary>
public class ClaudeKeys(VeriwornDbContext db, IDataProtectionProvider protection, IClaudeVisionClient vision, IHostEnvironment env) : IClaudeKeys
{
    private const string Purpose = "Wornprint.Company.ClaudeApiKey.v1";
    private readonly IDataProtector _protector = protection.CreateProtector(Purpose);

    /// <summary>Where the encryption keys of the old names are.</summary>
    internal DirectoryInfo OldKeys { get; init; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ASP.NET", "DataProtection-Keys"));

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
        catch (CryptographicException) { }

        // Saved before the app name was fixed to "Wornprint" (Program.cs)? Then it was encrypted under the old default
        // name - the folder the API ran from. Read it that way and re-save it under the current name, once.
        var key = UnprotectLegacy(stored);
        if (key is null) return null;
        var company = await db.Companies.FirstAsync(c => c.Id == companyId, ct);
        company.ClaudeApiKeyProtected = _protector.Protect(key);
        await db.SaveChangesAsync(ct);
        return key;
    }

    /// <summary>True if the company has a usable key.</summary>
    public async Task<bool> HasKeyAsync(int companyId, CancellationToken ct = default) =>
        !string.IsNullOrEmpty(await ForCompanyAsync(companyId, ct));

    /// <summary>The vision client, sending requests with the company's key. Throws with a clear message when it has none,
    /// or when a key is saved but can't be decrypted here (it was saved under different encryption keys).</summary>
    public async Task<IClaudeVisionClient> VisionForCompanyAsync(int companyId, CancellationToken ct = default)
    {
        var key = await ForCompanyAsync(companyId, ct);
        if (key is not null) return vision.WithApiKey(key);
        var saved = await db.Companies.AnyAsync(c => c.Id == companyId && c.ClaudeApiKeyProtected != null, ct);
        throw new InvalidOperationException(saved ? UnreadableKeyMessage : NoKeyMessage);
    }

    /// <summary>
    /// The message shown when there is no key to use. The key belongs to the company (Company Settings), not to the
    /// app's configuration.
    /// </summary>
    public const string NoKeyMessage =
        "This company has no Claude API key yet. A Company Admin can add one under Company Settings > AI.";

    public const string UnreadableKeyMessage =
        "This company's Claude API key is saved but can't be read by this server (it was saved under different encryption keys). " +
        "A Company Admin can enter it again under Company Settings > AI.";

    // ---- Keys saved under the old default application name ----

    private static readonly ConcurrentDictionary<string, IDataProtector?> Legacy = new(StringComparer.OrdinalIgnoreCase);

    private string? UnprotectLegacy(string stored)
    {
        foreach (var name in LegacyNames())
        {
            var protector = Legacy.GetOrAdd($"{OldKeys.FullName}|{name}", _ => CreateLegacyProtector(name));
            if (protector is null) continue;
            try { return protector.Unprotect(stored); }
            catch (CryptographicException) { }
        }
        return null;
    }

    /// <summary>The default application names the key may have been saved under: the folder the API started in
    /// (its content root, or its build output), with and without a trailing separator.</summary>
    private IEnumerable<string> LegacyNames() =>
        new[] { env.ContentRootPath, AppContext.BaseDirectory, OldFolder(env.ContentRootPath), OldFolder(AppContext.BaseDirectory) }
            .Where(p => !string.IsNullOrEmpty(p))
            .SelectMany(p => new[] { Path.TrimEndingDirectorySeparator(p), Path.TrimEndingDirectorySeparator(p) + Path.DirectorySeparatorChar })
            .Distinct(StringComparer.OrdinalIgnoreCase);

    /// <summary>The same folder before the projects were renamed from Wornprint (src\Wornprint.Api became Veriworn.API).</summary>
    private static string OldFolder(string path) =>
        path.Replace("Veriworn.API", Path.Combine("src", "Wornprint.Api"), StringComparison.OrdinalIgnoreCase);

    /// <summary>A protector on the same key ring (the per-user default folder) under an old application name. Never
    /// generates keys of its own.</summary>
    private IDataProtector? CreateLegacyProtector(string applicationName)
    {
        if (!OldKeys.Exists) return null;
        return DataProtectionProvider
            .Create(OldKeys, b => b.SetApplicationName(applicationName).DisableAutomaticKeyGeneration())
            .CreateProtector(Purpose);
    }
}
