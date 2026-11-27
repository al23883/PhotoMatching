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

/// <summary>A saved signature a user can sign reports and certificates with. A user can keep several.</summary>
public class UserSignature
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = "";
    public AppUser? Owner { get; set; }
    /// <summary>What the user calls it, e.g. "Full signature" or "Initials".</summary>
    public string Label { get; set; } = "";
    /// <summary>Name and role printed under the signature (fills the report builder's fields).</summary>
    public string? SignerName { get; set; }
    public string? SignerRole { get; set; }
    /// <summary>Transparent PNG (or the uploaded image).</summary>
    public byte[] Image { get; set; } = [];
    public string ContentType { get; set; } = "image/png";
    /// <summary>The one used when a new report is signed automatically.</summary>
    public bool IsDefault { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
