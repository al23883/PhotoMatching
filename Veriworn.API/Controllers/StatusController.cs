using Microsoft.AspNetCore.Mvc;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Status;

namespace Veriworn.API.Controllers;

/// <summary>Which model the API uses, and whether the company has an API key.</summary>
[Route(CompanyBaseController.Prefix + "status")]
public sealed class StatusController(IStatusService status) : CompanyBaseController
{
    [HttpGet]
    public Task<ApiStatusResponse> Get() => status.GetAsync();
}
