namespace Veriworn.Core.Models;

/// <summary>
/// The audit log: one row each time a report is issued, saying when, for which shirt and by whom. Only ever added to. It has
/// no links to other tables and keeps its own copy of the names, so it outlives a deleted shirt, company or account.
/// </summary>
public class ReportAuditLog
{
    public long Id { get; set; }
    /// <summary>The date and time of issue (UTC), the same as on the report.</summary>
    public DateTime IssuedUtc { get; set; }
    public int ShirtId { get; set; }
    public int CompanyId { get; set; }
    /// <summary>The report's reference, e.g. TM-000055.</summary>
    public string Reference { get; set; } = "";
    /// <summary>Which issue under that reference: 1 the first time, higher when re-issued.</summary>
    public int Issue { get; set; }
    /// <summary>The account that was signed in and issued it.</summary>
    public string? UserId { get; set; }
    public string? UserEmail { get; set; }
    /// <summary>The name printed on the report as its signer.</summary>
    public string SignerName { get; set; } = "";
}
