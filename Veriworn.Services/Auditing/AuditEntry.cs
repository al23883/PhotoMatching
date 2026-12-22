using Veriworn.Core.Enum;

namespace Veriworn.Services.Auditing;

/// <summary>Something to add to the audit log. The user's and company's names are looked up from their ids when not given.</summary>
public sealed record AuditEntry(AuditArea Area, string Action)
{
    public string? UserId { get; init; }
    /// <summary>Only needed when there is no account to look it up from (a failed sign-in).</summary>
    public string? UserEmail { get; init; }
    public int? CompanyId { get; init; }
    public string? CompanyName { get; init; }
    public int? ShirtId { get; init; }
    public string? Subject { get; init; }
    public string? Outcome { get; init; }
    public bool Succeeded { get; init; } = true;
    /// <summary>Leave it out when the shirt's last entry for this action had the same outcome (e.g. the grade hasn't changed).</summary>
    public bool OnlyIfOutcomeChanged { get; init; }
    public string? IpAddress { get; init; }
    public string? DeveloperInformation { get; init; }
}
