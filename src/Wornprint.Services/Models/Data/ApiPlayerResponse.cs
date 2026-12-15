namespace Wornprint.Services.Models.Data;

/// <summary>A player, with how many size records they have and the sizes and teams seen.</summary>
public sealed record ApiPlayerResponse(int PlayerId, string Name, int Records, List<string> Sizes, List<string> Teams, DateTime CreatedUtc);
