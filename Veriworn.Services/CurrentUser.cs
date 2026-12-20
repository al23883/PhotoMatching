using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Veriworn.Core.Helpers;
using Veriworn.Services.Helpers;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services;

/// <summary>Reads the signed-in user from the current HTTP request.</summary>
public sealed class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public ClaimsPrincipal Principal => http.HttpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
    public string? Id => Principal.Uid();
    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;
    public bool IsSiteAdmin => Principal.IsInRole(Roles.Admin);
}
