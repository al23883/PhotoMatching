namespace Wornprint.Services.Models.Status;

/// <summary>Which Claude model is configured, and whether an API key is set.</summary>
public sealed record ApiStatusResponse(string Model, bool ApiKeyConfigured);
