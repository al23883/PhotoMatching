using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Status;

namespace Wornprint.Api.Controllers;

/// <summary>Which model the API uses and whether it has an API key. Open to everyone.</summary>
[Route("api/status")]
public sealed class StatusController(IStatusService status) : ApiControllerBase
{
    [HttpGet]
    public ApiStatusResponse Get() => status.Get();
}
