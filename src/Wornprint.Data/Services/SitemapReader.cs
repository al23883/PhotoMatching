using System.Globalization;
using System.Xml.Linq;

namespace Wornprint.Data.Services;

/// <summary>Reads sitemap XML: the &lt;loc&gt; and &lt;lastmod&gt; of each &lt;url&gt;, or of each &lt;sitemap&gt; in a sitemap index.</summary>
public static class SitemapReader
{
    public static List<SitemapEntry> Read(string xml)
    {
        var doc = XDocument.Parse(xml);
        return doc.Descendants().Where(e => e.Name.LocalName is "url" or "sitemap")
            .Select(e => new SitemapEntry(
                e.Elements().FirstOrDefault(x => x.Name.LocalName == "loc")?.Value.Trim() ?? "",
                ParseDate(e.Elements().FirstOrDefault(x => x.Name.LocalName == "lastmod")?.Value)))
            .Where(x => x.Url.Length > 0)
            .ToList();
    }

    private static DateOnly? ParseDate(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateTimeOffset.TryParse(text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)
            ? DateOnly.FromDateTime(d.UtcDateTime) : null;
    }
}
