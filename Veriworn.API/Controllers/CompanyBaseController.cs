using Microsoft.AspNetCore.Authorization;
using Veriworn.API.Filters;

namespace Veriworn.API.Controllers;

/// <summary>
/// Base for everything that belongs to a company (shirts, libraries, results, files...). The company is part of the
/// address, and the signed-in user must be a member of it or a site admin.
/// </summary>
[Authorize]
[CompanyAccess]
public abstract class CompanyBaseController : BaseController
{
    /// <summary>What these controllers' routes start with.</summary>
    public const string Prefix = $"api/c/{{{CompanyAccessAttribute.RouteKey}}}/";
}
