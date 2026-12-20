namespace Veriworn.Services.Vision;

/// <summary>The AI provider refused or failed a request (bad key, rate limit, server error). Keeps the provider's own message.</summary>
public class VisionRequestException(string message, Exception inner) : Exception(message, inner);
