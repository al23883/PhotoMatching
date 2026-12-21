using Veriworn.Core.Models;

namespace Veriworn.Services.Helpers;

/// <summary>
/// What the examiner wants the AI to look for on a shirt (<see cref="Shirt.Notes"/>). It steers every AI step, so a shirt
/// can't be saved, analysed or searched for without it.
/// </summary>
public static class LookFor
{
    public const string Required = "Say what the AI should look for first: it's in the shirt's details, and every check is based on it.";

    public static bool IsMissing(string? notes) => string.IsNullOrWhiteSpace(notes);
}
