using System.Text.Json;
using System.Text.RegularExpressions;
using Veriworn.Core.Models;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Matching;

/// <summary>
/// The Remembrance poppy rule: when the fronts of both shirts can be seen and only one of them has a poppy, the photo
/// shows a different shirt, so it is discounted (not used, and never held against its game). Unsure never discounts.
/// </summary>
public static partial class Poppies
{
    public const string Yes = "Yes";
    public const string No = "No";
    public const string Unsure = "Unsure";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The answer if it is one of the three known ones, otherwise null.</summary>
    public static string? Known(string? answer) => answer is Yes or No or Unsure ? answer : null;

    /// <summary>True when one shirt clearly has a poppy and the other clearly doesn't.</summary>
    public static bool Mismatch(string? onShirt, string? inPhoto) => (onShirt, inPhoto) is (Yes, No) or (No, Yes);

    /// <summary>Whether this comparison is discounted for a poppy. One made before the poppy was asked about is read from its notes.</summary>
    public static bool Mismatch(Comparison c) => c.PoppyOnShirt is null && c.PoppyInPhoto is null
        ? NotedOnlyInPhoto(c.AdditionalObservationsJson)
        : Mismatch(c.PoppyOnShirt, c.PoppyInPhoto);

    /// <summary>
    /// Older comparisons only: a note that describes a poppy in the photo and also says the reference shirt has none.
    /// Both must be said outright; anything less is not enough to discount the photo.
    /// </summary>
    internal static bool NotedOnlyInPhoto(string? additionalObservationsJson)
    {
        if (string.IsNullOrWhiteSpace(additionalObservationsJson)) return false;
        try
        {
            return JsonSerializer.Deserialize<List<AdditionalObservation>>(additionalObservationsJson, JsonOptions)?
                .Any(o => SaysOnlyInPhoto(o.Description)) ?? false;
        }
        catch (JsonException) { return false; }
    }

    private static bool SaysOnlyInPhoto(string? description)
    {
        var parts = (description ?? "").Split(['.', ';'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Any(p => Poppy().IsMatch(p) && !Reference().IsMatch(p) && !Absent().IsMatch(p))
            && parts.Any(p => Reference().IsMatch(p) && Absent().IsMatch(p));
    }

    [GeneratedRegex(@"\bpoppy\b", RegexOptions.IgnoreCase)]
    private static partial Regex Poppy();

    [GeneratedRegex(@"\breference\b", RegexOptions.IgnoreCase)]
    private static partial Regex Reference();

    [GeneratedRegex(@"\b(no|none|not|without|absent|lacks|missing)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Absent();
}
