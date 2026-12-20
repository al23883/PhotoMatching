using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Veriworn.API.Controllers.Administrator;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Lookups;

namespace Veriworn.API.Controllers;

/// <summary>Dropdown values for everyone who is signed in (admins edit them through <see cref="AdminLookupsController"/>).</summary>
[Authorize]
[Route("api/lookups")]
public sealed class LookupsController(ILookupService lookups) : BaseController
{
    [HttpGet]
    public Task<ApiLookupsResponse> Get() => lookups.GetAsync();
}
