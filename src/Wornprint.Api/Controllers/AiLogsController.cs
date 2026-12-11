using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.AiLogs;

namespace Wornprint.Api.Controllers;

/// <summary>The AI log: every request sent to Claude and its response, for a shirt, a run, or one photo in a run.</summary>
[Authorize]
[Route("api/ai-logs")]
public sealed class AiLogsController(IAiLogService logs) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiAiLogListResponse>> List([FromQuery] ApiAiLogQuery query) => FromResult(await logs.ListAsync(query));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiAiLogDetailResponse>> Get(long id) => FromResult(await logs.GetAsync(id));
}
