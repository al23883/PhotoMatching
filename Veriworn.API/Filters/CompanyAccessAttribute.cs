using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Veriworn.Services.Interfaces;

namespace Veriworn.API.Filters;

/// <summary>
/// Opens the company named in the address ({company} in the route) before the action runs. Someone with no access to it
/// gets the same 404 as for a company that doesn't exist, so addresses can't be used to find out who is a customer.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class CompanyAccessAttribute : Attribute, IAsyncAuthorizationFilter
{
    public const string RouteKey = "company";

    /// <summary>Lets a site admin in without being a member: for a company's settings only.</summary>
    public bool AllowSiteAdmin { get; init; }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var company = context.HttpContext.RequestServices.GetRequiredService<ICurrentCompany>();
        var slug = context.RouteData.Values[RouteKey] as string;
        if (!await company.OpenAsync(slug, AllowSiteAdmin, context.HttpContext.RequestAborted)) context.Result = new NotFoundResult();
    }
}
