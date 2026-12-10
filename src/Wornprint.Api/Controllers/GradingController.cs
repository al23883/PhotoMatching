using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Grading;

namespace Wornprint.Api.Controllers;

/// <summary>A shirt's grading answers and the grade they give under the fixed grading rules.</summary>
[Authorize]
[Route("api/shirts/{shirtId:int}/grading")]
public sealed class GradingController(IGradingService grading) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiGradingResponse>> Get(int shirtId) => FromResult(await grading.GetAsync(shirtId));

    [HttpPut]
    public async Task<ActionResult<ApiGradingResponse>> Save(int shirtId, ApiGradingRequest request) => FromResult(await grading.SaveAsync(shirtId, request));
}
