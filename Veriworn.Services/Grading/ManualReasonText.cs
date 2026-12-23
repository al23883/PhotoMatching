namespace Veriworn.Services.Grading;

/// <summary>
/// The examiner's reason for a grade given by hand, laid out for the report. The words are printed as written: the
/// report's wording rules would change things like "reference 1234" or "100% cotton".
/// </summary>
public static class ManualReasonText
{
    /// <summary>The most page 1 has room for. A longer reason starts there and is printed in full on the evidence page.</summary>
    public const int PageOneLimit = 400;

    /// <summary>The reason's paragraphs (one per line typed), each starting with a capital and ending like a sentence.</summary>
    public static List<string> Paragraphs(string? reason) =>
        [.. (reason ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Tidy)];

    /// <summary>What page 1 shows: all of it, or the start of a long one.</summary>
    public static string PageOne(string? reason)
    {
        var text = string.Join(" ", Paragraphs(reason));
        if (text.Length <= PageOneLimit) return text;
        var start = text[..PageOneLimit];
        // Whole sentences when they give a fair amount of it, otherwise whole words.
        var sentence = start.LastIndexOf(". ", StringComparison.Ordinal);
        if (sentence >= PageOneLimit / 2) return $"{start[..(sentence + 1)]} Continued on the evidence page.";
        var word = start.LastIndexOf(' ');
        return $"{(word > 0 ? start[..word] : start).TrimEnd('.', ',', ';', ':')}… Continued on the evidence page.";
    }

    public static bool IsLong(string? reason) => string.Join(" ", Paragraphs(reason)).Length > PageOneLimit;

    private static string Tidy(string line) =>
        char.ToUpperInvariant(line[0]) + line[1..] + (char.IsLetterOrDigit(line[^1]) || line[^1] is ')' or '%' or '"' or '”' or '’' ? "." : "");
}
