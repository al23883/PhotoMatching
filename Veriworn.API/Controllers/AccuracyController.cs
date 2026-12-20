using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Accuracy;

namespace Veriworn.API.Controllers;

/// <summary>How the app's verdicts compare with the photos examiners confirmed or rejected (current company).</summary>
[Route(CompanyBaseController.Prefix + "accuracy")]
public sealed class AccuracyController(IAccuracyService accuracy) : CompanyBaseController
{
    [HttpGet]
    public Task<ApiAccuracyResponse> Get() => accuracy.GetAsync();
}
