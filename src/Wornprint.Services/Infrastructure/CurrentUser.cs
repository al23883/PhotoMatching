using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Wornprint.Services.Infrastructure;

/// <summary>Reads the signed-in user from the current HTTP request.</summary>
public sealed class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    public ClaimsPrincipal Principal => http.HttpContext?.User ?? new ClaimsPrincipal(new ClaimsIdentity());
    public string? Id => Principal.Uid();
    public bool IsAuthenticated => Principal.Identity?.IsAuthenticated == true;
    public bool IsSiteAdmin => Principal.IsInRole(Roles.Admin);
}
