using Veriworn.Core.Enum;

namespace Veriworn.Services.Models.Companies;

/// <summary>Adds someone who already has an account, by email.</summary>
public sealed record ApiAddMemberRequest(string Email, CompanyRole Role = CompanyRole.Member);
