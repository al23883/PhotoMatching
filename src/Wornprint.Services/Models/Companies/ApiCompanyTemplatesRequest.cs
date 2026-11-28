using System.Text.Json;

namespace Wornprint.Services.Models.Companies;

/// <summary>The report and certificate templates. Their shape belongs to the web app; the API only checks they are JSON objects.</summary>
public sealed record ApiCompanyTemplatesRequest(JsonElement? Report, JsonElement? Certificate);
