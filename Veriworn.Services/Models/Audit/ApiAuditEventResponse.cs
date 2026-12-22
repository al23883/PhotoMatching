using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Audit;

/// <summary>One audit log entry as listed: who did what, for which company, and when.</summary>
public sealed record ApiAuditEventResponse(
    long Id, DateTime CreatedUtc, DateTime LastUtc, int Count, int? CompanyId, string? CompanyName, string? UserId, string? UserName, string? UserEmail,
    AuditArea Area, string Action, string? Subject, string? Outcome, bool Succeeded, int? ShirtId, string? IpAddress);
