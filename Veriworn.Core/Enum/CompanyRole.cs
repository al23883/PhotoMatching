namespace Veriworn.Core.Enum;

/// <summary>
/// What a member can do in their company. Above both is the site-wide Admin (see <c>Roles.Admin</c>), who can do everything
/// in every company without being a member.
/// </summary>
public enum CompanyRole
{
    /// <summary>Uses the company's shirts, libraries and reports, and sees its settings but can't change them.</summary>
    User,
    /// <summary>
    /// Also changes the company's settings: details, logo and colours, app style, templates, AI key and members. A company
    /// always keeps at least one.
    /// </summary>
    CompanyAdmin,
}
