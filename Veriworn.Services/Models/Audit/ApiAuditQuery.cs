using Veriworn.Core.Enum;
using Veriworn.Services.Models.Data;

namespace Veriworn.Services.Models.Audit;

/// <summary>A page of the audit log. From and To are UTC; To is not included.</summary>
public sealed class ApiAuditQuery : ApiDataQuery
{
    public AuditArea? Area { get; set; }
    public int? CompanyId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public bool FailedOnly { get; set; }
    /// <summary>Leaves out the pages people opened, to show only what they did.</summary>
    public bool HidePageViews { get; set; }
}
