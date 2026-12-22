namespace Veriworn.Services.Models.Audit;

/// <summary>One audit log entry with its developer information (JSON), for the details window.</summary>
public sealed record ApiAuditEventDetailResponse(ApiAuditEventResponse Event, string? DeveloperInformation);
