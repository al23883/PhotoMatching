using System.Text.RegularExpressions;

namespace Veriworn.Services.Matching;

/// <summary>
/// Puts the AI's lab-style analysis text into everyday English for the results: "the reference" becomes "your shirt",
/// "cannot be resolved" becomes "can't be made out". Only the phrasing changes, never what was found or how sure it is.
/// Applied when the text is shown, so results already saved read better too; what the AI wrote stays as it was.
/// </summary>
public static partial class PlainEnglish
{
    // Things found on a shirt, which can follow "the reference" ("the reference streaks" = your shirt's streaks).
    private const string Things = "layout|pattern|mud|streaks?|marks?|stains?|patch|smears?|creases?|spikes?|bands?|lines?|zig-zag|crest|sponsor|logo|hem|collar";

    /// <summary>The AI's names for the shirt being checked. In order: the longer phrases come before the words inside them.</summary>
    private static readonly (Regex Find, string Put)[] ShirtNames =
    [
        P(@"\bits reference photos\b", "its photos"),
        P(@"\bthe reference (?:photo|image|picture)s?\b", "the photos of your shirt"),
        P(@"\bthe reference one\b", "the one on your shirt"),
        P(@"\bthe reference ones\b", "the ones on your shirt"),
        P($@"\bthe reference ({Things})(?:['’]s)?\b", "your shirt's $1"),
        P(@"\bthe ((?:short|long)-sleeved) (?:target|reference)(?: shirt)?\b", "your $1 shirt"),
        P(@"\bthe (?:reference(?: shirt)?|target shirt)\b", "your shirt"),
        // "The target" on its own is only the shirt in these phrases: it is also what a bullseye-like shape gets called.
        P(@"\b(agrees? with|consistent with|fits?|match(?:es)?) the target\b(?! (?:shape|pattern|motif))", "$1 your shirt"),
        P(@"\bas the target (does|is)\b", "as your shirt $1"),
        P(@"\b((?:short|long)-sleeved,? like) the target\b", "$1 your shirt"),
        P(@"\bthe target['’]s\b", "your shirt's"),
        P(@"\breference (?=has|shows)", "your shirt "),
    ];

    private static readonly (Regex Find, string Put)[] Phrases =
    [
        P(@"\bthe match (?=has|shows)", "the shirt in this photo "),
        P(@"\bin the match shirt\b", "on the shirt in this photo"),
        P(@"\bthe match shirt\b", "the shirt in this photo"),
        P(@"\bthe match photo(?:graph)?\b", "this photo"),
        P(@"\b(?:cannot|can['’]t|can not) be (?:clearly )?resolved\b", "can't be made out"),
        P(@"\bis not (?:clearly )?(?:resolved|resolvable)\b", "isn't clear enough to see"),
        P(@"\bare not (?:clearly )?(?:resolved|resolvable)\b", "aren't clear enough to see"),
        P(@"\bis resolved\b", "can be made out"),
        P(@"\b(can|could) be resolved\b", "$1 be made out"),
        P(@"\b(to|cannot|can['’]t|couldn['’]t) resolve\b", "$1 make out"),
        P(@"\bneither confirms nor excludes (?:this individual|your) shirt\b", "doesn't tell us either way whether this is your shirt"),
        P(@"\bis consistent with\b", "fits with"),
        P(@"\bare consistent with\b", "fit with"),
        P(@"\bmatch-specific\b", "from one match only"),
        P(@"\b(?:heavily|strongly|very|too) foreshortened\b", "seen at a sharp angle"),
        P(@"\bforeshortened\b", "seen at an angle"),
        P(@"\bobscured\b", "hidden"),
        P(@"\bat this resolution\b", "in a photo this size"),
        P(@"\bcannot\b", "can't"),
        P(@"\bdoes not\b", "doesn't"),
        P(@"\bdo not\b", "don't"),
        P(@"\bis not\b", "isn't"),
        P(@"\bare not\b", "aren't"),
    ];

    public static string Of(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text ?? "";
        return Put(YourShirt(SideBySide().Replace(text, SideBySideText)), Phrases);
    }

    /// <summary>
    /// Only the shirt's names changed to "your shirt", for words that must otherwise stay as written (the report). A
    /// "target" that is a shape in the shirt's pattern is left alone.
    /// </summary>
    public static string YourShirt(string text) => Put(text, ShirtNames);

    private static string Put(string t, (Regex Find, string Put)[] phrases)
    {
        foreach (var (find, put) in phrases)
            t = find.Replace(t, m =>
            {
                var words = m.Result(put);
                return char.IsUpper(m.Value[0]) ? char.ToUpperInvariant(words[0]) + words[1..] : words;
            });
        return t;
    }

    /// <summary>"1 photo", "3 photos".</summary>
    public static string Count(int n, string one) => $"{n} {one}{(n == 1 ? "" : "s")}";

    /// <summary>The side-by-side check's note, which is kept as labelled parts, as sentences.</summary>
    private static string SideBySideText(Match m)
    {
        if (m.Groups["kit"].Success)
            return "Not counted: this looks the same in photos from different games, so it's probably part of the kit's design rather " +
                "than something unique to your shirt. If your shirt was worn in all of those games, you can change the answer.";
        var (yours, photo) = (m.Groups["yours"].Value, m.Groups["photo"].Value);
        return m.Groups["verdict"].Value switch
        {
            "the same on both shirts" => $"This looks the same on both shirts. {photo}",
            "different" => $"This looks different. On your shirt: {yours} In this photo: {photo}",
            _ => $"This can't be made out well enough to compare. {photo}",
        };
    }

    private static (Regex, string) P(string find, string put) => (new Regex(find, RegexOptions.IgnoreCase | RegexOptions.Compiled), put);

    // Written by InvestigationRunner.ApplyFineCheck and ApplyKitControl.
    [GeneratedRegex(@"^(?<kit>Not counted: kit feature\..*?)?Side-by-side check: (?<verdict>the same on both shirts|different|can't be resolved on the match shirt)\. " +
        @"Reference: (?<yours>.*?) Match: (?<photo>.*?) \(First look: .*\)$", RegexOptions.Singleline)]
    private static partial Regex SideBySide();
}
