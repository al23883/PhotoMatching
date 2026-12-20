using Microsoft.AspNetCore.Identity;
using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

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
    /// <summary>Transparent PNG (or the uploaded image), as a stored file (kind <see cref="StoredFileKind.UserSignature"/>).</summary>
    public int FileId { get; set; }
    /// <summary>The one used when a new report is signed automatically.</summary>
    public bool IsDefault { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
