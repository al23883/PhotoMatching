using System.Text.Json;
using System.Text.RegularExpressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Matching;

/// <summary>
/// The marks (mud, stains, blood) a comparison saw on the shirt in the match photo that aren't on the customer's shirt. On
/// an unwashed shirt each one contradicts the photo (spec section 3, mud and stain rule), so only a real mark on the shirt
/// itself counts. The AI's notes also cover marks on the shorts, socks, gloves, base layer or skin, and shirts that look
/// clean: neither says anything against this shirt.
/// </summary>
public static partial class MissingMarks
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static List<AdditionalObservation> Of(Comparison c) => Of(c.AdditionalObservationsJson, c.ObservedSleeveLength);

    /// <param name="sleeveLength">The sleeve length seen in the photo: on a short-sleeved shirt a forearm is never the shirt.</param>
    public static List<AdditionalObservation> Of(string? additionalObservationsJson, string? sleeveLength = null)
    {
        if (string.IsNullOrWhiteSpace(additionalObservationsJson)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<AdditionalObservation>>(additionalObservationsJson, JsonOptions)?
                .Where(o => o.Category == nameof(FeatureCategory.MudOrStain) && !OffTheShirt(o, sleeveLength) && !SaysClean(o.Description ?? ""))
                .ToList() ?? [];
        }
        catch (JsonException) { return []; }
    }

    private static bool OffTheShirt(AdditionalObservation o, string? sleeveLength) =>
        OtherItem().IsMatch(o.Region ?? "") || SaidOffTheShirt().IsMatch(o.Description ?? "")
        || (sleeveLength == "Short" && Forearm().IsMatch(o.Region ?? ""));

    /// <summary>A note that the shirt looks clean, with no mark described before it ("Dark smear on the hem; the rest looks clean") or as an exception to it.</summary>
    private static bool SaysClean(string description) =>
        Clean().Match(description) is { Success: true } m
        && !Mark().IsMatch(description[..m.Index])
        && !Exception().IsMatch(description[m.Index..]);

    // Where the mark is, unless the words only say what it is next to ("side panel above the shorts").
    [GeneratedRegex(@"(?<!\b(?:above|near|beside|by|over|meets)\s+(?:the\s+)?)\b(?:shorts|socks?|gloves?|boots?|base[- ]layers?|undershirt|thighs?|knees?|shins?|skin|face|hair)\b", RegexOptions.IgnoreCase)]
    private static partial Regex OtherItem();

    [GeneratedRegex(@"\bnot (?:on )?the shirt\b|\b(?:on|to) the undershirt\b|(?<!\band )\b(?:on|to) (?:the|both) (?:\S+ ){0,2}base[- ]layer", RegexOptions.IgnoreCase)]
    private static partial Regex SaidOffTheShirt();

    [GeneratedRegex(@"\b(?:forearms?|wrists?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Forearm();

    [GeneratedRegex(@"^\s*no\b|\b(?:looks?|appears?|is|are)\s+(?:\w+\s+)?clean\b|\b(?:no|without) (?:visible|distinct|obvious|heavy|clear|significant)\b[^.;]*\b(?:mud|grass|dirt|stains?|marks?)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Clean();

    [GeneratedRegex(@"\b(?:mud|dirt|marks?|smears?|smudges?|streaks?|stains?|specks?|speckles?|spots?|scuffs?|blood)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Mark();

    [GeneratedRegex(@"\b(?:but|except(?: for)?|apart from|aside from|other than)\b(?!\s+(?:\w+\s+)?(?:rain|water|wet|sweat|movement|wrinkles|creases))", RegexOptions.IgnoreCase)]
    private static partial Regex Exception();
}
