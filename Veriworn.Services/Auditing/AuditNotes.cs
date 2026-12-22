using Veriworn.Core.Enum;

namespace Veriworn.Services.Auditing;

/// <summary>
/// One per request: a service that knows better than the controller what was done says so here, and the audit log uses it
/// in place of the controller's own wording.
/// </summary>
public sealed class AuditNotes
{
    public AuditArea? Area { get; private set; }
    public string? Action { get; private set; }
    public string? Outcome { get; private set; }
    /// <summary>What it was about, when the address the request was sent to doesn't say.</summary>
    public AuditSubjectName? Subject { get; private set; }

    public void Set(AuditArea area, string action, string? outcome, AuditSubjectName? subject = null) =>
        (Area, Action, Outcome, Subject) = (area, action, outcome, subject);
}
