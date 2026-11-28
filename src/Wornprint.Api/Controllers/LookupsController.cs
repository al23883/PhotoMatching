using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Lookups;

namespace Wornprint.Api.Controllers;

/// <summary>Dropdown values for everyone who is signed in (admins edit them through <see cref="AdminLookupsController"/>).</summary>
[Authorize]
[Route("api/lookups")]
public sealed class LookupsController(ILookupService lookups) : ApiControllerBase
{
    [HttpGet]
    public Task<ApiLookupsResponse> Get() => lookups.GetAsync();
}
