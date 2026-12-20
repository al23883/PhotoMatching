namespace Veriworn.Mws;

/// <summary>A URL from a sitemap, with its last-modified date when given.</summary>
public sealed record SitemapEntry(string Url, DateOnly? LastModified);
