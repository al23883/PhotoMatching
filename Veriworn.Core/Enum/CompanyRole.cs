namespace Veriworn.Core.Enum;

/// <summary>What a member can do in a company.</summary>
public enum CompanyRole
{
    /// <summary>Uses the company's shirts, libraries and reports.</summary>
    Member,
    /// <summary>Also edits the company's branding and templates, and manages members.</summary>
    Admin,
    /// <summary>Same as Admin, and can delete the company. A company always keeps at least one owner.</summary>
    Owner,
}
