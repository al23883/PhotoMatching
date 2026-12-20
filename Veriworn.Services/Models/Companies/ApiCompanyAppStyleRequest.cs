using System.Text.Json;

namespace Veriworn.Services.Models.Companies;

/// <summary>
/// How the company's pages look: buttons, stepper and menu. The shape belongs to the web app (utils/appStyle.js), which only
/// uses values it knows; the API only checks it is a JSON object. Null goes back to the standard look.
/// </summary>
public sealed record ApiCompanyAppStyleRequest(JsonElement? AppStyle);
