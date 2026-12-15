using Wornprint.Core.Domain;

namespace Wornprint.Services.Models.Data;

/// <summary>A page of the spider's queue, optionally only pages in one state.</summary>
public sealed class ApiPageQuery : ApiDataQuery
{
    public ScrapePageStatus? Status { get; set; }
}
