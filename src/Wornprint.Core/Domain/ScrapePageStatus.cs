namespace Wornprint.Core.Domain;

/// <summary>Where a page is in the spider's queue. Skipped pages were fetched but aren't football shirts (or have no size).</summary>
public enum ScrapePageStatus { Pending, Done, Skipped, Failed }
