using System.Linq.Expressions;
using Wornprint.Core;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Models.Shirts;

namespace Wornprint.Services.Mapping;

public static class ShirtMapper
{
    /// <summary>Database projection for the shirts list.</summary>
    public static readonly Expression<Func<Shirt, ApiShirtSummaryResponse>> ToSummary = s => new ApiShirtSummaryResponse(
        s.Id, s.Title, s.Club, s.Season, s.KitType, s.PlayerName, s.SquadNumber, s.FingerprintStatus,
        s.Images.Count, s.Features.Count,
        // The photo the user picked as default, otherwise the first one (by view).
        s.Images.OrderByDescending(i => i.IsDefault).ThenBy(i => i.View).ThenBy(i => i.Id).Select(i => (int?)i.Id).FirstOrDefault(),
        s.IsCountry);

    /// <summary>A shirt with its photos (by view) and its live features (permanent first, most distinctive first).</summary>
    public static ApiShirtDetailResponse ToDetail(this Shirt s) => new(
        s.Id, s.Title, s.Club, s.Season, s.KitType, s.Manufacturer, s.PlayerName, s.SquadNumber, s.NameOnBack, s.Notes,
        string.IsNullOrEmpty(s.MatchOn) ? [] : s.MatchOn.Split(','),
        s.FingerprintStatus, s.FingerprintUtc, s.FingerprintSummary, s.FingerprintError, s.ObservedKit,
        s.Images.OrderBy(i => i.View).Select(i => i.ToResponse()).ToList(),
        s.Features.Where(f => !f.Archived).OrderBy(f => f.Permanence).ThenByDescending(f => f.Distinctiveness).ThenBy(f => f.Id)
            .Select(f => f.ToResponse()).ToList(),
        s.SleeveLength,
        s.IsCountry);

    /// <summary>Copies the request onto the shirt, tidying the text.</summary>
    public static Shirt Apply(this Shirt s, ApiShirtRequest r)
    {
        s.Title = string.IsNullOrWhiteSpace(r.Title) ? "Untitled shirt" : r.Title.Trim();
        s.Club = Text.Clean(r.Club); s.IsCountry = r.IsCountry; s.Season = Text.Clean(r.Season); s.KitType = Text.Clean(r.KitType); s.Manufacturer = Text.Clean(r.Manufacturer);
        s.PlayerName = Text.Clean(r.PlayerName); s.SquadNumber = Text.Clean(r.SquadNumber); s.NameOnBack = Text.Clean(r.NameOnBack); s.Notes = Text.Clean(r.Notes);
        s.MatchOn = MatchTargets.Normalize(r.MatchOn);
        s.SleeveLength = Sleeves.ShirtSleeve(r.SleeveLength);
        return s;
    }
}
