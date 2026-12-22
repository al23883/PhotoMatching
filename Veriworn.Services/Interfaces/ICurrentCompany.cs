using Veriworn.Core.Enum;

namespace Veriworn.Services.Interfaces;

/// <summary>
/// The company named in the request's address (/api/c/{company}/...), once the signed-in user is known to have access to
/// it. Everything a service reads or changes must belong to this company. With no company in the address, Id is null and
/// nothing matches it, so nothing can be seen.
/// </summary>
public interface ICurrentCompany
{
    int? Id { get; }

    /// <summary>The company's name in web addresses.</summary>
    string? Slug { get; }

    /// <summary>The user's role in the company. A site admin has the highest in every company.</summary>
    CompanyRole? Role { get; }

    /// <summary>
    /// Opens the company for this request if the user belongs to it, or is a site admin. False: treat it as not found.
    /// </summary>
    Task<bool> OpenAsync(string? slug, CancellationToken ct = default);
}
