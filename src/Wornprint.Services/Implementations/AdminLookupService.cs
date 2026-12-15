using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Data;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Mapping;
using Wornprint.Services.Models.Admin;

namespace Wornprint.Services.Implementations;

public sealed class AdminLookupService(WornprintDbContext db) : IAdminLookupService
{
    public async Task<List<ApiAdminLookupResponse>> ListAsync()
    {
        var rows = await db.Lookups.Include(l => l.Country).OrderBy(l => l.Kind).ThenBy(l => l.SortOrder).ThenBy(l => l.Value).ToListAsync();
        var shirts = await db.Shirts.Select(s => new { s.Club, s.IsCountry, s.KitType, s.Manufacturer }).ToListAsync();
        var used = new Dictionary<LookupKind, Dictionary<string, int>>
        {
            [LookupKind.KitType] = CountUses(shirts.Select(s => s.KitType)),
            [LookupKind.Manufacturer] = CountUses(shirts.Select(s => s.Manufacturer)),
        };
        // Clubs and countries are counted separately, so a club and a country of the same name don't share a count.
        var clubs = CountUses(shirts.Where(s => !s.IsCountry).Select(s => s.Club));
        var countries = CountUses(shirts.Where(s => s.IsCountry).Select(s => s.Club));
        int Used(LookupValue l) => l.Kind == LookupKind.ClubCountry
            ? (l.IsCountry ? countries : clubs).GetValueOrDefault(l.Value)
            : used.TryGetValue(l.Kind, out var d) ? d.GetValueOrDefault(l.Value) : 0;
        // Player shirt-size records that name each team or competition.
        var teamRecords = await db.PlayerShirtSizes.Where(s => s.TeamId != null).GroupBy(s => s.TeamId!.Value).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
        var competitionRecords = await db.PlayerShirtSizes.Where(s => s.CompetitionId != null).GroupBy(s => s.CompetitionId!.Value)
            .Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        return rows.Select(l => l.ToAdminResponse(Used(l), teamRecords.GetValueOrDefault(l.Id) + competitionRecords.GetValueOrDefault(l.Id))).ToList();
    }

    public async Task<ServiceResult<ApiIdResponse>> CreateAsync(ApiLookupItemRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Value)) return ServiceError.BadRequest("Value is required.");
        var value = request.Value.Trim();
        if (await db.Lookups.AnyAsync(l => l.Kind == request.Kind && l.Value == value)) return ServiceError.BadRequest("That value already exists.");
        var countryId = await CountryIdAsync(request.Kind, request.IsCountry, request.CountryId);
        if (countryId.Error is not null) return countryId.Error;
        var max = await db.Lookups.Where(l => l.Kind == request.Kind).Select(l => (int?)l.SortOrder).MaxAsync() ?? -1;
        var row = new LookupValue { Kind = request.Kind, Value = value, Color1 = Text.Clean(request.Color1), Color2 = Text.Clean(request.Color2), SortOrder = max + 1,
            IsCountry = request.Kind == LookupKind.ClubCountry && request.IsCountry, CountryId = countryId.Value };
        db.Lookups.Add(row);
        await db.SaveChangesAsync();
        return new ApiIdResponse(row.Id);
    }

    public async Task<ServiceResult> UpdateAsync(int id, ApiLookupItemRequest request)
    {
        var row = await db.Lookups.FindAsync(id);
        if (row is null) return ServiceError.NotFound();
        if (string.IsNullOrWhiteSpace(request.Value)) return ServiceError.BadRequest("Value is required.");
        var isCountry = row.Kind == LookupKind.ClubCountry && request.IsCountry;
        var countryId = await CountryIdAsync(row.Kind, isCountry, request.CountryId);
        if (countryId.Error is not null) return countryId.Error;
        if (countryId.Value == id) return ServiceError.BadRequest("A value can't be its own country.");
        if (row.IsCountry && !isCountry && await db.Lookups.AnyAsync(l => l.CountryId == id))
            return ServiceError.BadRequest("Clubs or competitions belong to this country, so it must stay a country.");
        row.CountryId = countryId.Value;
        row.Value = request.Value.Trim();
        row.Color1 = Text.Clean(request.Color1);
        row.Color2 = Text.Clean(request.Color2);
        row.IsCountry = isCountry;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var row = await db.Lookups.FindAsync(id);
        if (row is null) return ServiceError.NotFound();
        var records = await db.PlayerShirtSizes.CountAsync(s => s.TeamId == id || s.CompetitionId == id);
        if (records > 0) return ServiceError.BadRequest($"{records} player shirt-size record(s) use “{row.Value}”, so it can't be deleted.");
        // Clubs and competitions in this country keep their rows, without a country.
        await db.Lookups.Where(l => l.CountryId == id).ExecuteUpdateAsync(s => s.SetProperty(l => l.CountryId, (int?)null));
        db.Lookups.Remove(row);
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    /// <summary>Checks a club's or competition's country: it must be a club-and-country value marked as a country. Null for other kinds.</summary>
    private async Task<(int? Value, ServiceError? Error)> CountryIdAsync(LookupKind kind, bool isCountry, int? countryId)
    {
        var canHaveCountry = kind == LookupKind.Competition || (kind == LookupKind.ClubCountry && !isCountry);
        if (!canHaveCountry || countryId is null) return (null, null);
        var ok = await db.Lookups.AnyAsync(l => l.Id == countryId && l.Kind == LookupKind.ClubCountry && l.IsCountry);
        return ok ? (countryId, null) : (null, ServiceError.BadRequest("Choose a country from the Clubs & Countries values."));
    }

    /// <summary>How many shirts use each value (ignoring case and surrounding spaces).</summary>
    private static Dictionary<string, int> CountUses(IEnumerable<string?> values) => values.Where(v => !string.IsNullOrWhiteSpace(v))
        .GroupBy(v => v!.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(x => x.Key, x => x.Count(), StringComparer.OrdinalIgnoreCase);
}
