using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.AiLogs;

namespace Veriworn.API.Controllers;

/// <summary>The AI log: every request sent to Claude and its response, for a shirt, a run, or one photo in a run.</summary>
[Route(CompanyBaseController.Prefix + "ai-logs")]
public sealed class AiLogsController(IAiLogService logs) : CompanyBaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiAiLogListResponse>> List([FromQuery] ApiAiLogQuery query) => FromResult(await logs.ListAsync(query));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiAiLogDetailResponse>> Get(long id) => FromResult(await logs.GetAsync(id));
}
