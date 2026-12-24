using System.Linq.Expressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Services.Matching;
using Veriworn.Services.Models.Shirts;

namespace Veriworn.Services.Helpers;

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
        s.FingerprintStatus, s.FingerprintUtc, s.FingerprintSummary, s.FingerprintError, s.ObservedKit,
        s.Images.OrderBy(i => i.View).Select(i => i.ToResponse()).ToList(),
        s.Features.Where(f => !f.Archived).OrderBy(f => f.Permanence).ThenByDescending(f => f.Distinctiveness).ThenBy(f => f.Id)
            .Select(f => f.ToResponse()).ToList(),
        s.SleeveLength,
        s.IsCountry,
        s.PhotosChanged,
        s.NotesChanged,
        new ApiShirtCustomer(s.CustomerFirstName, s.CustomerSurname, s.CustomerEmail, s.CustomerPhone, s.CustomerAddress));

    /// <summary>Copies the request onto the shirt, tidying the text.</summary>
    public static Shirt Apply(this Shirt s, ApiShirtRequest r)
    {
        s.Title = string.IsNullOrWhiteSpace(r.Title) ? "Untitled shirt" : r.Title.Trim();
        s.Club = Text.Clean(r.Club); s.IsCountry = r.IsCountry; s.Season = Text.Clean(r.Season); s.KitType = Text.Clean(r.KitType); s.Manufacturer = Text.Clean(r.Manufacturer);
        s.PlayerName = Text.Clean(r.PlayerName); s.SquadNumber = Text.Clean(r.SquadNumber); s.NameOnBack = Text.Clean(r.NameOnBack)?.ToUpperInvariant(); s.Notes = Text.Clean(r.Notes);
        s.SleeveLength = Sleeves.ShirtSleeve(r.SleeveLength);
        return s;
    }

    /// <summary>Copies the customer's details onto the shirt, tidying the text and keeping it to the column sizes.</summary>
    public static Shirt Apply(this Shirt s, ApiShirtCustomer c)
    {
        s.CustomerFirstName = Text.Clean(c.FirstName, 100);
        s.CustomerSurname = Text.Clean(c.Surname, 100);
        s.CustomerEmail = Text.Clean(c.Email, 256);
        s.CustomerPhone = Text.Clean(c.Phone, 30);
        s.CustomerAddress = Text.Clean(c.Address, 500);
        return s;
    }
}
