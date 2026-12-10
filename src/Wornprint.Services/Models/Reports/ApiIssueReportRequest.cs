namespace Wornprint.Services.Models.Reports;

/// <summary>
/// Sign-off: issue (or re-issue) the shirt's report. SignatureId picks one of the signer's saved signatures (null: their
/// default). When the grade is flagged for human review, ReviewConfirmed must be true and ReviewNote says what was decided.
/// BaseUrl is the site's address, for the "Verify online" line.
/// </summary>
public sealed record ApiIssueReportRequest(int? SignatureId, bool ReviewConfirmed, string? ReviewNote, string? BaseUrl);
