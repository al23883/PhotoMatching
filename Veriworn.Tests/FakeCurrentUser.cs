using System.Security.Claims;
using Veriworn.Services.Interfaces;

namespace Veriworn.Tests;

/// <summary>A signed-in user for tests; a null id is someone who isn't signed in.</summary>
public sealed class FakeCurrentUser(string? id, bool siteAdmin = false) : ICurrentUser
{
    public ClaimsPrincipal Principal { get; } = new(new ClaimsIdentity());
    public string? Id => id;
    public bool IsAuthenticated => id is not null;
    public bool IsSiteAdmin => siteAdmin;
}
