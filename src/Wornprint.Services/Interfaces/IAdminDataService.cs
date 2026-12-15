using Wornprint.Services.Models.Common;
using Wornprint.Services.Models.Data;

namespace Wornprint.Services.Interfaces;

/// <summary>
/// Admin view of the player shirt-size data the spider collects, control of the spider job, and CSV export.
/// Teams, competitions and countries are dropdown values (see <see cref="IAdminLookupService"/>).
/// </summary>
public interface IAdminDataService
{
    Task<ApiDataSummaryResponse> SummaryAsync();

    Task<ApiPagedResponse<ApiPlayerResponse>> PlayersAsync(ApiDataQuery query);

    /// <summary>Adds a player. Refused when one with the same name (ignoring case, accents and spacing) exists.</summary>
    Task<ServiceResult<ApiIdResponse>> CreatePlayerAsync(ApiPlayerRequest request);

    /// <summary>Renames a player. Refused when the new name belongs to another player.</summary>
    Task<ServiceResult> UpdatePlayerAsync(int playerId, ApiPlayerRequest request);

    /// <summary>Deletes a player. Refused while shirt-size records name them.</summary>
    Task<ServiceResult> DeletePlayerAsync(int playerId);

    Task<ApiPagedResponse<ApiShirtSizeResponse>> SizesAsync(ApiSizeQuery query);

    /// <summary>The records matching the query (all of them, not one page) as a CSV download.</summary>
    Task<ServiceResult<ApiFileResponse>> ExportSizesAsync(ApiSizeQuery query, CancellationToken ct);

    Task<ServiceResult> DeleteSizeAsync(int sizeId);

    Task<ApiPagedResponse<ApiDataSourceResponse>> SourcesAsync(ApiDataQuery query);

    Task<ApiPagedResponse<ApiScrapeRunResponse>> RunsAsync(ApiDataQuery query);

    /// <summary>One run, with its log.</summary>
    Task<ServiceResult<ApiScrapeRunResponse>> RunAsync(int runId);

    /// <summary>The spider's page queue (its checkpoint).</summary>
    Task<ApiPagedResponse<ApiScrapePageResponse>> PagesAsync(ApiPageQuery query);

    Task<ApiSpiderStatusResponse> SpiderStatusAsync();

    Task<ServiceResult> StartSpiderAsync(ApiStartSpiderRequest request);

    ServiceResult StopSpider();
}
