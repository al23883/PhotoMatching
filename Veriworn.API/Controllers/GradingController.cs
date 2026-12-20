using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Grading;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's grading answers and the grade they give under the fixed grading rules.</summary>
[Route(CompanyBaseController.Prefix + "shirts/{shirtId:int}/grading")]
public sealed class GradingController(IGradingService grading) : CompanyBaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiGradingResponse>> Get(int shirtId) => FromResult(await grading.GetAsync(shirtId));

    [HttpPut]
    public async Task<ActionResult<ApiGradingResponse>> Save(int shirtId, ApiGradingRequest request) => FromResult(await grading.SaveAsync(shirtId, request));
}
