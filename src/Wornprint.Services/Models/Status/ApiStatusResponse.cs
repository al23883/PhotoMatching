namespace Wornprint.Services.Models.Status;

/// <summary>
/// The model in use, and whether the company the user is working in has a Claude API key (true when signed out,
/// since there is nothing to warn about). <c>CanManageCompany</c> says whether the user could add the key themselves.
/// </summary>
public sealed record ApiStatusResponse(string Model, bool ApiKeyConfigured, int? CompanyId = null, bool CanManageCompany = false);
