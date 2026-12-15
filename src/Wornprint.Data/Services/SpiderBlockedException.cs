namespace Wornprint.Data.Services;

/// <summary>The site refused the spider (403, repeated 429s, a challenge page). The run stops and records why; it never tries to get around it.</summary>
public sealed class SpiderBlockedException(string message) : Exception(message);
