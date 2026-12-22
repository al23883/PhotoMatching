using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Models.Data;

namespace Veriworn.API.Controllers.Administrator;

/// <summary>
/// Admin control of the shirt-size spider (start, stop, restart, status), browsing what it collected, and CSV export.
/// Teams, competitions and countries are managed as dropdown values.
/// </summary>
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/data")]
public sealed class AdminDataController(IAdminDataService data) : BaseController
{
    [HttpGet("summary")]
    public Task<ApiDataSummaryResponse> Summary() => data.SummaryAsync();

    [HttpGet("spider")]
    public Task<ApiSpiderStatusResponse> SpiderStatus() => data.SpiderStatusAsync();

    [Audit(AuditArea.ReferenceData, "Shirt-size spider started", KeepRequest = true)]
    [HttpPost("spider/start")]
    public async Task<ActionResult> StartSpider(ApiStartSpiderRequest request) => FromResult(await data.StartSpiderAsync(request));

    [Audit(AuditArea.ReferenceData, "Shirt-size spider stopped")]
    [HttpPost("spider/stop")]
    public ActionResult StopSpider() => FromResult(data.StopSpider());

    [HttpGet("players")]
    public Task<ApiPagedResponse<ApiPlayerResponse>> Players([FromQuery] ApiDataQuery query) => data.PlayersAsync(query);

    [Audit(AuditArea.ReferenceData, "Player added", Subject = AuditSubject.Player, KeepRequest = true)]
    [HttpPost("players")]
    public async Task<ActionResult<ApiIdResponse>> CreatePlayer(ApiPlayerRequest request) => FromResult(await data.CreatePlayerAsync(request));

    [Audit(AuditArea.ReferenceData, "Player renamed", Subject = AuditSubject.Player, KeepRequest = true)]
    [HttpPut("players/{id:int}")]
    public async Task<ActionResult> UpdatePlayer(int id, ApiPlayerRequest request) => FromResult(await data.UpdatePlayerAsync(id, request));

    [Audit(AuditArea.ReferenceData, "Player deleted", Subject = AuditSubject.Player)]
    [HttpDelete("players/{id:int}")]
    public async Task<ActionResult> DeletePlayer(int id) => FromResult(await data.DeletePlayerAsync(id));

    [HttpGet("sizes")]
    public Task<ApiPagedResponse<ApiShirtSizeResponse>> Sizes([FromQuery] ApiSizeQuery query) => data.SizesAsync(query);

    /// <summary>Every record matching the filters and search (not just one page), as CSV.</summary>
    [Audit(AuditArea.ReferenceData, "Size records exported")]
    [HttpGet("sizes/export")]
    public async Task<ActionResult> ExportSizes([FromQuery] ApiSizeQuery query, CancellationToken ct) => FromFile(await data.ExportSizesAsync(query, ct));

    [Audit(AuditArea.ReferenceData, "Size record deleted")]
    [HttpDelete("sizes/{id:int}")]
    public async Task<ActionResult> DeleteSize(int id) => FromResult(await data.DeleteSizeAsync(id));

    [HttpGet("sources")]
    public Task<ApiPagedResponse<ApiDataSourceResponse>> Sources([FromQuery] ApiDataQuery query) => data.SourcesAsync(query);

    [HttpGet("runs")]
    public Task<ApiPagedResponse<ApiScrapeRunResponse>> Runs([FromQuery] ApiDataQuery query) => data.RunsAsync(query);

    [HttpGet("runs/{id:int}")]
    public async Task<ActionResult<ApiScrapeRunResponse>> Run(int id) => FromResult(await data.RunAsync(id));

    [HttpGet("pages")]
    public Task<ApiPagedResponse<ApiScrapePageResponse>> Pages([FromQuery] ApiPageQuery query) => data.PagesAsync(query);
}
