namespace Veriworn.Services.Helpers;

/// <summary>Text on its way into a CSV file.</summary>
public static class CsvText
{
    /// <summary>
    /// A value starting like a formula gets a ' in front, so a spreadsheet shows it instead of running it. Captions, file
    /// names and scraped text come from other people. Plain numbers are left alone, or "-5" would stop being one.
    /// </summary>
    public static string NoFormula(string value) =>
        value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r'
            && !double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)
            ? $"'{value}" : value;
}
