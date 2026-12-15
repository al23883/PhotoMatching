using Microsoft.AspNetCore.Identity;

namespace Wornprint.Data;

/// <summary>An application user. Identity handles the email, password hash, roles, etc.</summary>
public class AppUser : IdentityUser
{
    /// <summary>Optional display name shown in the UI; falls back to the email.</summary>
    public string? DisplayName { get; set; }

    /// <summary>
    /// The company the user is working in: lists of shirts, libraries and reports show this company's, and new ones
    /// are created in it. Must be one of the user's memberships (checked on every request).
    /// </summary>
    public int? CurrentCompanyId { get; set; }

    /// <summary>Sign new reports with the default saved signature automatically.</summary>
    public bool UseDefaultSignature { get; set; } = true;

    public List<UserSignature> Signatures { get; set; } = [];
    public List<CompanyMember> Companies { get; set; } = [];
}
