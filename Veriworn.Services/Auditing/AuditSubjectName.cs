namespace Veriworn.Services.Auditing;

/// <summary>What an audited request was about: its name, and the shirt it belongs to when there is one.</summary>
public sealed record AuditSubjectName(string? Name, int? ShirtId = null);
