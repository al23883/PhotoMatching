using Veriworn.Core.Enum;
using Veriworn.Services.Auditing;

namespace Veriworn.Services.Interfaces;

/// <summary>Finds the name of what an audited request is about.</summary>
public interface IAuditSubjects
{
    /// <summary>The subject with this id, or null when there is none (or it belongs to another company).</summary>
    Task<AuditSubjectName?> FindAsync(AuditSubject subject, string? id);
}
