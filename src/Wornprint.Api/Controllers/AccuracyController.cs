using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Accuracy;

namespace Wornprint.Api.Controllers;

/// <summary>How the app's verdicts compare with the photos examiners confirmed or rejected (current company).</summary>
[Authorize]
[Route("api/accuracy")]
public sealed class AccuracyController(IAccuracyService accuracy) : ApiControllerBase
{
    [HttpGet]
    public Task<ApiAccuracyResponse> Get() => accuracy.GetAsync();
}
