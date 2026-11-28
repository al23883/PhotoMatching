using System.Security.Claims;

namespace Wornprint.Services.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The current user's id, or null when not signed in.</summary>
    public static string? Uid(this ClaimsPrincipal p) => p.FindFirstValue(ClaimTypes.NameIdentifier);
}
