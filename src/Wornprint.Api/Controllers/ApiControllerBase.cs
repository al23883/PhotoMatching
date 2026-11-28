using Microsoft.AspNetCore.Mvc;
using Wornprint.Api.Mapping;
using Wornprint.Services.Models.Common;

namespace Wornprint.Api.Controllers;

/// <summary>Base for the API controllers: they call a service and send back what it returns.</summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult FromResult(ServiceResult result) => this.ToActionResult(result);

    protected ActionResult<T> FromResult<T>(ServiceResult<T> result) => this.ToActionResult(result);

    protected ActionResult FromFile(ServiceResult<ApiFileResponse> result) => this.ToFileResult(result);
}
