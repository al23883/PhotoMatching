using Wornprint.Core.Domain;
using Wornprint.Services.Models.Data;

namespace Wornprint.Services.Mapping;

public static class AdminDataMapper
{
    public static ApiScrapeRunResponse ToResponse(this ScrapeRun r, bool withLog) => new(r.RunId, r.Status, r.FromScratch, r.StartedBy, r.StartedUtc,
        r.HeartbeatUtc, r.FinishedUtc, r.PagesTotal, r.PagesFinished, r.PagesFetched, r.PagesSkipped, r.PagesFailed, r.RecordsAdded,
        r.RecordsUpdated, r.RecordsUnchanged, r.LastError, r.StopReason, withLog ? r.Log : null);
}
