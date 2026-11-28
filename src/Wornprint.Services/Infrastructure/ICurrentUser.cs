using System.Security.Claims;

namespace Wornprint.Services.Infrastructure;

/// <summary>The signed-in user making the current request.</summary>
public interface ICurrentUser
{
    ClaimsPrincipal Principal { get; }

    /// <summary>The user's id, or null when not signed in.</summary>
    string? Id { get; }

    bool IsAuthenticated { get; }

    /// <summary>True for site admins (the Identity "Admin" role).</summary>
    bool IsSiteAdmin { get; }
}
