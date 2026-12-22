using Veriworn.Core.Models;
using Veriworn.Services.Models.Audit;

namespace Veriworn.Services.Helpers;

public static class AuditMapper
{
    public static ApiAuditEventResponse ToResponse(AuditEvent a) => new(
        a.Id, Utc(a.CreatedUtc), Utc(a.LastUtc), a.Count, a.CompanyId, a.CompanyName, a.UserId, a.UserName, a.UserEmail,
        a.Area, a.Action, a.Subject, a.Outcome, a.Succeeded, a.ShirtId, a.IpAddress);

    // The database doesn't say its times are UTC; without this the browser would show them as local time, an hour out in summer.
    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
}
