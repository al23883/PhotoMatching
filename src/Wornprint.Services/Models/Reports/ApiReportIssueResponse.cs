namespace Wornprint.Services.Models.Reports;

/// <summary>One past issue of a report, for the re-grade history.</summary>
public sealed record ApiReportIssueResponse(int Issue, DateTime IssuedUtc, string Kind, string Headline, string SignerName, string? SignerRole);
