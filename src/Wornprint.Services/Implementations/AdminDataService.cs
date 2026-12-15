using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Common;
using Wornprint.Services.Models.Data;

namespace Wornprint.Services.Implementations;

public sealed class AdminDataService(WornprintDbContext db, ISpiderJob spider, IOptions<SpiderOptions> spiderOptions, ICurrentUser user) : IAdminDataService
{

    public async Task<ApiDataSummaryResponse> SummaryAsync()
    {
        var lookups = await db.Lookups.Where(l => l.Kind == LookupKind.ClubCountry || l.Kind == LookupKind.Competition)
            .GroupBy(l => new { l.Kind, l.IsCountry }).Select(g => new { g.Key.Kind, g.Key.IsCountry, Count = g.Count() }).ToListAsync();
        int Count(LookupKind kind, bool? isCountry) => lookups.Where(x => x.Kind == kind && (isCountry is null || x.IsCountry == isCountry)).Sum(x => x.Count);
        return new ApiDataSummaryResponse(
            await db.Players.CountAsync(), await db.PlayerShirtSizes.CountAsync(), await db.DataSources.CountAsync(),
            Count(LookupKind.ClubCountry, false), Count(LookupKind.Competition, null), Count(LookupKind.ClubCountry, true),
            await db.ScrapeRuns.CountAsync(), await db.ScrapePages.CountAsync());
    }

    public async Task<ApiPagedResponse<ApiPlayerResponse>> PlayersAsync(ApiDataQuery query)
    {
        var q = db.Players.AsNoTracking();
        var key = NameKey.Normalize(query.Search);
        if (key.Length > 0) q = q.Where(p => p.NormalizedName.Contains(key));
        var sizes = db.PlayerShirtSizes;
        q = (query.SortBy?.ToLowerInvariant(), query.Descending) switch
        {
            ("records", false) => q.OrderBy(p => sizes.Count(s => s.PlayerId == p.PlayerId)).ThenBy(p => p.Name),
            ("records", true) => q.OrderByDescending(p => sizes.Count(s => s.PlayerId == p.PlayerId)).ThenBy(p => p.Name),
            ("createdutc", false) => q.OrderBy(p => p.CreatedUtc),
            ("createdutc", true) => q.OrderByDescending(p => p.CreatedUtc),
            (_, true) => q.OrderByDescending(p => p.Name),
            _ => q.OrderBy(p => p.Name),
        };
        var (page, size) = Paging(query);
        var total = await q.CountAsync();
        var rows = await q.Skip((page - 1) * size).Take(size).Select(p => new
        {
            p.PlayerId, p.Name, p.CreatedUtc,
            Records = sizes.Count(s => s.PlayerId == p.PlayerId),
            Sizes = sizes.Where(s => s.PlayerId == p.PlayerId).Select(s => s.Size).Distinct().ToList(),
            Teams = sizes.Where(s => s.PlayerId == p.PlayerId && s.Team != null).Select(s => s.Team!.Value).Distinct().ToList(),
        }).AsSplitQuery().ToListAsync();
        return new(rows.Select(r => new ApiPlayerResponse(r.PlayerId, r.Name, r.Records, r.Sizes.Order().ToList(), r.Teams.Order().ToList(), r.CreatedUtc)).ToList(),
            total, page, size);
    }

    public async Task<ServiceResult<ApiIdResponse>> CreatePlayerAsync(ApiPlayerRequest request)
    {
        var name = NameKey.Tidy(request.Name);
        if (name.Length == 0) return ServiceError.BadRequest("Name is required.");
        if (name.Length > 150) return ServiceError.BadRequest("Name can be at most 150 characters.");
        var key = NameKey.Normalize(name);
        if (await db.Players.AnyAsync(p => p.NormalizedName == key)) return ServiceError.BadRequest($"A player called “{name}” already exists.");
        var player = new Player { Name = name, NormalizedName = key };
        db.Players.Add(player);
        await db.SaveChangesAsync();
        return new ApiIdResponse(player.PlayerId);
    }

    public async Task<ServiceResult> UpdatePlayerAsync(int playerId, ApiPlayerRequest request)
    {
        var player = await db.Players.FindAsync(playerId);
        if (player is null) return ServiceError.NotFound();
        var name = NameKey.Tidy(request.Name);
        if (name.Length == 0) return ServiceError.BadRequest("Name is required.");
        if (name.Length > 150) return ServiceError.BadRequest("Name can be at most 150 characters.");
        var key = NameKey.Normalize(name);
        if (await db.Players.AnyAsync(p => p.NormalizedName == key && p.PlayerId != playerId))
            return ServiceError.BadRequest($"Another player is already called “{name}”.");
        player.Name = name;
        player.NormalizedName = key;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeletePlayerAsync(int playerId)
    {
        var player = await db.Players.FindAsync(playerId);
        if (player is null) return ServiceError.NotFound();
        var records = await db.PlayerShirtSizes.CountAsync(s => s.PlayerId == playerId);
        if (records > 0) return ServiceError.BadRequest($"{records} player shirt-size record(s) name “{player.Name}”, so they can't be deleted.");
        db.Players.Remove(player);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ApiPagedResponse<ApiShirtSizeResponse>> SizesAsync(ApiSizeQuery query)
    {
        var q = Filter(query);
        var desc = query.Descending;
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "player" => desc ? q.OrderByDescending(s => s.Player.Name) : q.OrderBy(s => s.Player.Name),
            "size" => desc ? q.OrderByDescending(s => s.Size) : q.OrderBy(s => s.Size),
            "team" => desc ? q.OrderByDescending(s => s.Team!.Value) : q.OrderBy(s => s.Team!.Value),
            "competition" => desc ? q.OrderByDescending(s => s.Competition!.Value) : q.OrderBy(s => s.Competition!.Value),
            "season" => desc ? q.OrderByDescending(s => s.Season) : q.OrderBy(s => s.Season),
            "game" => desc ? q.OrderByDescending(s => s.Game) : q.OrderBy(s => s.Game),
            "source" => desc ? q.OrderByDescending(s => s.Source.Name) : q.OrderBy(s => s.Source.Name),
            "date" => desc ? q.OrderByDescending(s => s.Date) : q.OrderBy(s => s.Date),
            _ => q.OrderByDescending(s => s.Date).ThenByDescending(s => s.SizeId),
        };
        var (page, size) = Paging(query);
        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * size).Take(size).Select(s => new ApiShirtSizeResponse(
            s.SizeId, s.PlayerId, s.Player.Name, s.Size, s.TeamId, s.Team != null ? s.Team.Value : null,
            s.Team != null && s.Team.Country != null ? s.Team.Country.Value : null,
            s.CompetitionId, s.Competition != null ? s.Competition.Value : null, s.Stage, s.Season, s.Game, s.Date, s.SourceId, s.Source.Name,
            s.SourceUrl, s.UpdatedUtc))
            .ToListAsync();
        return new(items, total, page, size);
    }

    public async Task<ServiceResult<ApiFileResponse>> ExportSizesAsync(ApiSizeQuery query, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await SizeCsvExporter.WriteAsync(Filter(query), ms, ct);
        return new ApiFileResponse("text/csv; charset=utf-8", ms.ToArray()) { DownloadName = $"player-shirt-sizes-{DateTime.UtcNow:yyyy-MM-dd}.csv", NoCache = true };
    }

    /// <summary>The records matching a query's filters and search, unordered and unpaged.</summary>
    private IQueryable<PlayerShirtSize> Filter(ApiSizeQuery query)
    {
        var q = db.PlayerShirtSizes.AsNoTracking();
        if (query.PlayerId is { } playerId) q = q.Where(s => s.PlayerId == playerId);
        if (query.TeamId is { } teamId) q = q.Where(s => s.TeamId == teamId);
        if (query.CompetitionId is { } competitionId) q = q.Where(s => s.CompetitionId == competitionId);
        if (query.SourceId is { } sourceId) q = q.Where(s => s.SourceId == sourceId);
        if (query.RunId is { } runId) q = q.Where(s => s.RunId == runId);
        var search = NameKey.Tidy(query.Search);
        if (search.Length > 0)
        {
            var key = NameKey.Normalize(search);
            q = q.Where(s => s.Player.NormalizedName.Contains(key) || s.Size == search
                || (s.Team != null && s.Team.Value.Contains(search)) || (s.Competition != null && s.Competition.Value.Contains(search))
                || (s.Game != null && s.Game.Contains(search)) || (s.Season != null && s.Season.Contains(search)) || s.Source.Name.Contains(search));
        }
        return q;
    }

    public async Task<ApiPagedResponse<ApiDataSourceResponse>> SourcesAsync(ApiDataQuery query)
    {
        var q = db.DataSources.AsNoTracking();
        var search = NameKey.Tidy(query.Search);
        if (search.Length > 0) q = q.Where(s => s.Name.Contains(search) || (s.BaseUrl != null && s.BaseUrl.Contains(search)));
        var sizes = db.PlayerShirtSizes;
        q = (query.SortBy?.ToLowerInvariant(), query.Descending) switch
        {
            ("records", false) => q.OrderBy(s => sizes.Count(x => x.SourceId == s.SourceId)),
            ("records", true) => q.OrderByDescending(s => sizes.Count(x => x.SourceId == s.SourceId)),
            (_, true) => q.OrderByDescending(s => s.Name),
            _ => q.OrderBy(s => s.Name),
        };
        var (page, size) = Paging(query);
        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * size).Take(size)
            .Select(s => new ApiDataSourceResponse(s.SourceId, s.Name, s.BaseUrl, s.Notes, sizes.Count(x => x.SourceId == s.SourceId), s.CreatedUtc))
            .ToListAsync();
        return new(items, total, page, size);
    }

    public async Task<ApiPagedResponse<ApiScrapeRunResponse>> RunsAsync(ApiDataQuery query)
    {
        await new SizeSpider(db, spiderOptions.Value).MarkDeadRunsAsync();
        var q = db.ScrapeRuns.AsNoTracking();
        var (page, size) = Paging(query);
        var total = await q.CountAsync();
        // The log is left out of lists; it can be long.
        var items = await q.OrderByDescending(r => r.RunId).Skip((page - 1) * size).Take(size)
            .Select(r => new ApiScrapeRunResponse(r.RunId, r.Status, r.FromScratch, r.StartedBy, r.StartedUtc, r.HeartbeatUtc, r.FinishedUtc,
                r.PagesTotal, r.PagesFinished, r.PagesFetched, r.PagesSkipped, r.PagesFailed, r.RecordsAdded, r.RecordsUpdated, r.RecordsUnchanged,
                r.LastError, r.StopReason, null))
            .ToListAsync();
        return new(items, total, page, size);
    }

    public async Task<ServiceResult<ApiScrapeRunResponse>> RunAsync(int runId)
    {
        var run = await db.ScrapeRuns.AsNoTracking().FirstOrDefaultAsync(r => r.RunId == runId);
        return run is null ? ServiceError.NotFound() : run.ToResponse(withLog: true);
    }

    public async Task<ApiPagedResponse<ApiScrapePageResponse>> PagesAsync(ApiPageQuery query)
    {
        var q = db.ScrapePages.AsNoTracking();
        if (query.Status is { } status) q = q.Where(p => p.Status == status);
        var search = NameKey.Tidy(query.Search);
        if (search.Length > 0) q = q.Where(p => p.Url.Contains(search) || (p.Note != null && p.Note.Contains(search)));
        q = (query.SortBy?.ToLowerInvariant(), query.Descending) switch
        {
            ("fetchedutc", false) => q.OrderBy(p => p.FetchedUtc),
            ("fetchedutc", true) => q.OrderByDescending(p => p.FetchedUtc),
            ("status", false) => q.OrderBy(p => p.Status).ThenBy(p => p.PageId),
            ("status", true) => q.OrderByDescending(p => p.Status).ThenBy(p => p.PageId),
            (_, true) => q.OrderByDescending(p => p.PageId),
            _ => q.OrderBy(p => p.PageId),
        };
        var (page, size) = Paging(query);
        var total = await q.CountAsync();
        var items = await q.Skip((page - 1) * size).Take(size)
            .Select(p => new ApiScrapePageResponse(p.PageId, p.Url, p.Status, p.Note, p.Attempts, p.LastModified, p.FetchedUtc)).ToListAsync();
        return new(items, total, page, size);
    }

    public async Task<ApiSpiderStatusResponse> SpiderStatusAsync()
    {
        await new SizeSpider(db, spiderOptions.Value).MarkDeadRunsAsync();
        var latest = await db.ScrapeRuns.AsNoTracking().OrderByDescending(r => r.RunId).FirstOrDefaultAsync();
        var counts = await db.ScrapePages.GroupBy(p => p.Status).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        int C(ScrapePageStatus s) => counts.GetValueOrDefault(s);
        var o = spiderOptions.Value;
        return new ApiSpiderStatusResponse(latest?.Status == ScrapeRunStatus.Running, spider.IsRunning, latest?.ToResponse(withLog: true),
            counts.Values.Sum(), C(ScrapePageStatus.Pending), C(ScrapePageStatus.Done), C(ScrapePageStatus.Skipped), C(ScrapePageStatus.Failed),
            o.UserAgent, o.MinDelaySeconds, o.MaxDelaySeconds);
    }

    public async Task<ServiceResult> StartSpiderAsync(ApiStartSpiderRequest request)
    {
        await new SizeSpider(db, spiderOptions.Value).MarkDeadRunsAsync();
        if (spider.IsRunning || await db.ScrapeRuns.AnyAsync(r => r.Status == ScrapeRunStatus.Running))
            return ServiceError.BadRequest("The spider is already running (here or in the console app). Stop it first.");
        if (request.MaxPages is < 0) return ServiceError.BadRequest("The page limit can't be negative.");
        return spider.Start(request.FromScratch, request.MaxPages, user.Principal.Identity?.Name ?? user.Id)
            ? ServiceResult.Success() : ServiceError.BadRequest("The spider is already running.");
    }

    public ServiceResult StopSpider() =>
        spider.Stop() ? ServiceResult.Success() : ServiceError.BadRequest("The spider isn't running in this app. A run in the console app is stopped with Ctrl+C there.");

    public async Task<ServiceResult> DeleteSizeAsync(int sizeId)
    {
        var deleted = await db.PlayerShirtSizes.Where(s => s.SizeId == sizeId).ExecuteDeleteAsync();
        return deleted == 0 ? ServiceError.NotFound() : ServiceResult.Success();
    }

    private static (int Page, int Size) Paging(ApiDataQuery query) => (Math.Max(1, query.Page), Math.Clamp(query.PageSize, 1, 200));
}
