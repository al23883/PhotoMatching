using System.Security.Cryptography;

namespace Veriworn.Services.Helpers;

/// <summary>
/// An issued report's reference, e.g. TM-000123-K7QF-9XM2. The number counts up, so the random code after it is what
/// stops anyone opening other reports on the public verify page by trying the next number.
/// </summary>
public static class ReportReference
{
    /// <summary>No 0/O or 1/I, so a code read off a certificate can't be typed wrong that way. 32 letters, 8 of them: 2^40 codes.</summary>
    private const string Alphabet = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const int CodeLength = 8;

    public static string New(string prefix, int id)
    {
        var code = RandomNumberGenerator.GetString(Alphabet, CodeLength);
        return $"{prefix}{id:D6}-{code[..4]}-{code[4..]}";
    }

    /// <summary>A reference as typed or scanned, ready to look up: upper case, spaces removed. Null when it can't be one.</summary>
    public static string? Normalise(string? typed)
    {
        var key = new string((typed ?? "").Where(c => !char.IsWhiteSpace(c)).ToArray()).ToUpperInvariant();
        return key.Length is 0 or > 40 ? null : key;
    }
}
