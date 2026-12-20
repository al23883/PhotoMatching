using Veriworn.Core.Enum;

namespace Veriworn.Core.Models;

/// <summary>A user's membership of a company.</summary>
public class CompanyMember
{
    public int CompanyId { get; set; }
    public Company? Company { get; set; }
    public string UserId { get; set; } = "";
    public AppUser? User { get; set; }
    public CompanyRole Role { get; set; } = CompanyRole.Member;
    public DateTime JoinedUtc { get; set; } = DateTime.UtcNow;
}
