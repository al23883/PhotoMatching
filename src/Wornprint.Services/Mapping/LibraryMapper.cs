using System.Linq.Expressions;
using Wornprint.Core.Domain;
using Wornprint.Data.Services;
using Wornprint.Services.Models.Libraries;
using Wornprint.Services.Models.SourceImages;

namespace Wornprint.Services.Mapping;

public static class LibraryMapper
{
    /// <summary>Database projection for the libraries list (counts ignore photos that have gone missing).</summary>
    public static readonly Expression<Func<ImageLibrary, ApiLibrarySummaryResponse>> ToSummary = l => new ApiLibrarySummaryResponse(
        l.Id, l.Name, l.Kind, l.Location, l.LastIndexedUtc,
        l.Images.Count(i => !i.Missing),
        l.Images.Where(i => !i.Missing).Select(i => i.EventName).Distinct().Count());

    /// <summary>Database projection for a library's photo list.</summary>
    public static readonly Expression<Func<SourceImage, ApiSourceImageResponse>> ToSourceImage = i => new ApiSourceImageResponse(
        i.Id, i.ExternalKey, i.EventName, i.EventDate, i.Caption, i.View);

    public static ApiIndexSummaryResponse ToResponse(this IndexSummary s) => new(s.Total, s.Added, s.Updated, s.Missing);
}
