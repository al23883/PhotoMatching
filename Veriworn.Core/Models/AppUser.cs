using Microsoft.AspNetCore.Identity;

namespace Veriworn.Core.Models;

/// <summary>An application user. Identity handles the email, password hash, roles, etc.</summary>
public class AppUser : IdentityUser
{
    /// <summary>Optional display name shown in the UI; falls back to the email.</summary>
    public string? DisplayName { get; set; }

    /// <summary>Sign new reports with the default saved signature automatically.</summary>
    public bool UseDefaultSignature { get; set; } = true;

    public List<UserSignature> Signatures { get; set; } = [];
    public List<CompanyMember> Companies { get; set; } = [];
}
