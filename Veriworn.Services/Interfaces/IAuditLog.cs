using Veriworn.Services.Auditing;

namespace Veriworn.Services.Interfaces;

/// <summary>Where what people do on the site is recorded. Failing to record something never fails the thing itself.</summary>
public interface IAuditLog
{
    Task WriteAsync(AuditEntry entry);
}
