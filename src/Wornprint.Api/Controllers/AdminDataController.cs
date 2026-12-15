using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Common;
using Wornprint.Services.Models.Data;

namespace Wornprint.Api.Controllers;

/// <summary>
/// Admin control of the shirt-size spider (start, stop, restart, status), browsing what it collected, and CSV export.
/// Teams, competitions and countries are managed as dropdown values.
/// </summary>
[Authorize(Roles = Roles.Admin)]
[Route("api/admin/data")]
public sealed class AdminDataController(IAdminDataService data) : ApiControllerBase
{
    [HttpGet("summary")]
    public Task<ApiDataSummaryResponse> Summary() => data.SummaryAsync();

    [HttpGet("spider")]
    public Task<ApiSpiderStatusResponse> SpiderStatus() => data.SpiderStatusAsync();

    [HttpPost("spider/start")]
    public async Task<ActionResult> StartSpider(ApiStartSpiderRequest request) => FromResult(await data.StartSpiderAsync(request));

    [HttpPost("spider/stop")]
    public ActionResult StopSpider() => FromResult(data.StopSpider());

    [HttpGet("players")]
    public Task<ApiPagedResponse<ApiPlayerResponse>> Players([FromQuery] ApiDataQuery query) => data.PlayersAsync(query);

    [HttpPost("players")]
    public async Task<ActionResult<ApiIdResponse>> CreatePlayer(ApiPlayerRequest request) => FromResult(await data.CreatePlayerAsync(request));

    [HttpPut("players/{id:int}")]
    public async Task<ActionResult> UpdatePlayer(int id, ApiPlayerRequest request) => FromResult(await data.UpdatePlayerAsync(id, request));

    [HttpDelete("players/{id:int}")]
    public async Task<ActionResult> DeletePlayer(int id) => FromResult(await data.DeletePlayerAsync(id));

    [HttpGet("sizes")]
    public Task<ApiPagedResponse<ApiShirtSizeResponse>> Sizes([FromQuery] ApiSizeQuery query) => data.SizesAsync(query);

    /// <summary>Every record matching the filters and search (not just one page), as CSV.</summary>
    [HttpGet("sizes/export")]
    public async Task<ActionResult> ExportSizes([FromQuery] ApiSizeQuery query, CancellationToken ct) => FromFile(await data.ExportSizesAsync(query, ct));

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
