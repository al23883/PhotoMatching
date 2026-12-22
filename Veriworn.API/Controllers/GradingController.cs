using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Grading;

namespace Veriworn.API.Controllers;

/// <summary>A shirt's grading answers and the grade they give under the fixed grading rules.</summary>
[Route(CompanyBaseController.Prefix + "shirts/{shirtId:int}/grading")]
public sealed class GradingController(IGradingService grading) : CompanyBaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiGradingResponse>> Get(int shirtId) => FromResult(await grading.GetAsync(shirtId));

    [Audit(AuditArea.Grading, "Grading answers saved", Subject = AuditSubject.Shirt, Id = "shirtId", KeepRequest = true)]
    [HttpPut]
    public async Task<ActionResult<ApiGradingResponse>> Save(int shirtId, ApiGradingRequest request) => FromResult(await grading.SaveAsync(shirtId, request));
}
