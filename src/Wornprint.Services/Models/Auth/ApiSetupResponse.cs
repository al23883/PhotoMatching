namespace Wornprint.Services.Models.Auth;

/// <summary>NeedsSetup: there are no accounts yet, so the first one (the admin) can be created.</summary>
public sealed record ApiSetupResponse(bool NeedsSetup);
