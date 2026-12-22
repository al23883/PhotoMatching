using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>
/// The audit log: one row for each thing someone did on the site, saying who, for which company, when and what. It has no
/// links to other tables and keeps its own copy of the names, so it outlives a deleted shirt, company or account.
/// (Issued reports also have a log of their own, <see cref="ReportAuditLog"/>, which the Issued Reports page is built from.)
/// </summary>
public class AuditEvent
{
    public long Id { get; set; }
    public DateTime CreatedUtc { get; set; }

    /// <summary>The company it was done in; null for things done outside one (e.g. signing in to several companies).</summary>
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }

    /// <summary>The account that did it; null for a failed sign-in with an email no account has.</summary>
    public string? UserId { get; set; }
    public string? UserName { get; set; }
    public string? UserEmail { get; set; }

    public AuditArea Area { get; set; }
    /// <summary>What was done, e.g. "Report issued".</summary>
    public string Action { get; set; } = "";
    /// <summary>What it was done to, by name, e.g. the shirt's title.</summary>
    public string? Subject { get; set; }
    /// <summary>What came of it, e.g. the grade given or the report's reference and version.</summary>
    public string? Outcome { get; set; }
    public bool Succeeded { get; set; } = true;

    public int? ShirtId { get; set; }

    /// <summary>
    /// How many times in a row it was done. Pages that save as you type would otherwise add a row for every change, so the
    /// same thing done again within a few minutes counts here instead.
    /// </summary>
    public int Count { get; set; } = 1;
    /// <summary>When it was last done; the same as <see cref="CreatedUtc"/> when done once.</summary>
    public DateTime LastUtc { get; set; }

    /// <summary>The address it was done from; null for work the server does itself.</summary>
    public string? IpAddress { get; set; }

    /// <summary>JSON for developers: the request, its status and timing, where it came from, and any error. Never passwords or keys.</summary>
    public string? DeveloperInformation { get; set; }
}
