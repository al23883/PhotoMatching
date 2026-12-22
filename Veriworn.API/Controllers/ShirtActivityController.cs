using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Filters;
using Veriworn.Core.Enum;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Audit;

namespace Veriworn.API.Controllers;

/// <summary>What someone does with a shirt that happens only in the web app, reported by it for the audit log.</summary>
[Route(CompanyBaseController.Prefix + "shirts/{shirtId:int}/activity")]
public sealed class ShirtActivityController(IShirtActivityService activity) : CompanyBaseController
{
    [Audit(AuditArea.Setup, "Activity reported", Subject = AuditSubject.Shirt, Id = "shirtId")]
    [HttpPost]
    public async Task<ActionResult> Record(int shirtId, ApiShirtActivityRequest request) => FromResult(await activity.RecordAsync(shirtId, request));
}
