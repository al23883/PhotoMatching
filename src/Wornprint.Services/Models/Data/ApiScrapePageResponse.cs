using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Data;

/// <summary>A page in the spider's queue.</summary>
public sealed record ApiScrapePageResponse(int PageId, string Url, ScrapePageStatus Status, string? Note, int Attempts, DateOnly? LastModified, DateTime? FetchedUtc);
