using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;

namespace Veriworn.Mws;

/// <summary>
/// Writes products read by the spider into PlayerShirtSizes. Teams (clubs and national teams), countries and competitions
/// are dropdown values; players have their own table. Any that don't exist yet are created, matched on their name
/// ignoring case, accents and extra spaces (<see cref="NameKey"/>). A record is keyed on the site's product id, so reading
/// a page again updates its record instead of adding another. Call <see cref="LoadAsync"/> once, then
/// <see cref="Write"/> per product, and save the context.
/// </summary>
public sealed class SizeRecordWriter(VeriwornDbContext db, DataSource source, RunLog log)
{
    private readonly Dictionary<LookupKind, Dictionary<string, LookupValue>> _lookups = [];
    private readonly Dictionary<LookupKind, int> _nextSort = [];
    private readonly Dictionary<string, Player> _players = [];
    private readonly Dictionary<string, PlayerShirtSize> _sizes = [];

    public async Task LoadAsync(CancellationToken ct)
    {
        var lookups = await db.Lookups.Where(l => l.Kind == LookupKind.ClubCountry || l.Kind == LookupKind.Competition).ToListAsync(ct);
        foreach (var kind in new[] { LookupKind.ClubCountry, LookupKind.Competition })
        {
            var ofKind = lookups.Where(l => l.Kind == kind).OrderBy(l => l.SortOrder).ThenBy(l => l.Id).ToList();
            var map = new Dictionary<string, LookupValue>();
            foreach (var l in ofKind) map.TryAdd(NameKey.Normalize(l.Value), l);
            _lookups[kind] = map;
            _nextSort[kind] = ofKind.Count == 0 ? 0 : ofKind.Max(l => l.SortOrder) + 1;
        }
        foreach (var p in await db.Players.ToListAsync(ct)) _players.TryAdd(p.NormalizedName, p);
        // Players and dropdown values are already tracked, so these records' navigations fill in from them.
        foreach (var s in await db.PlayerShirtSizes.Where(s => s.SourceId == source.SourceId).ToListAsync(ct)) _sizes.TryAdd(s.SourceKey, s);
    }

    public SizeWriteOutcome Write(MwsProduct product, ScrapeRun run)
    {
        var player = Player(Cut(product.Player, 150)!);
        var teamCountry = Country(product.TeamCountry);
        var team = Lookup(LookupKind.ClubCountry, product.Team, teamCountry);
        var competition = Lookup(LookupKind.Competition, product.Competition, null);
        var size = Cut(product.Size, 20)!;
        var game = Cut(product.Game, 300);
        var stage = Cut(product.Stage, 100);
        var season = Cut(product.Season, 20);
        var url = Cut(product.Url, 1000);
        var key = Cut(product.ProductId, 400)!;

        if (!_sizes.TryGetValue(key, out var row))
        {
            row = new PlayerShirtSize { Source = source, SourceKey = key };
            Apply(row, player, size, team, competition, game, stage, season, product.Date, url, run);
            db.PlayerShirtSizes.Add(row);
            _sizes[key] = row;
            return SizeWriteOutcome.Added;
        }
        var changed = row.Player != player || row.Size != size || row.Team != team || row.Competition != competition || row.Game != game
            || row.Stage != stage || row.Season != season || row.Date != product.Date || row.SourceUrl != url;
        if (!changed) return SizeWriteOutcome.Unchanged;
        Apply(row, player, size, team, competition, game, stage, season, product.Date, url, run);
        row.UpdatedUtc = DateTime.UtcNow;
        return SizeWriteOutcome.Updated;
    }

    private static void Apply(PlayerShirtSize row, Player player, string size, LookupValue? team, LookupValue? competition, string? game,
        string? stage, string? season, DateOnly? date, string? url, ScrapeRun run)
    {
        // Navigations only: new players and teams have no id until they are saved, and EF sets the foreign keys from these.
        row.Player = player;
        row.Size = size;
        row.Team = team;
        row.Competition = competition;
        row.Game = game;
        row.Stage = stage;
        row.Season = season;
        row.Date = date;
        row.SourceUrl = url;
        row.RunId = run.RunId;
    }

    private Player Player(string name)
    {
        var key = NameKey.Normalize(name);
        if (_players.TryGetValue(key, out var player)) return player;
        player = new Player { Name = name, NormalizedName = key };
        db.Players.Add(player);
        _players[key] = player;
        log.Add($"New player \"{name}\".");
        return player;
    }

    /// <summary>A country: a club-and-country dropdown value marked as a country (national team).</summary>
    private LookupValue? Country(string? name)
    {
        if (name is null) return null;
        if (_lookups[LookupKind.ClubCountry].TryGetValue(NameKey.Normalize(name), out var found)) return found.IsCountry ? found : null;
        return Add(LookupKind.ClubCountry, name, isCountry: true, country: null, "country");
    }

    /// <summary>A club or national team, or a competition, with its country when known (filled in if missing, never changed).</summary>
    private LookupValue? Lookup(LookupKind kind, string? name, LookupValue? country)
    {
        if (name is null) return null;
        if (_lookups[kind].TryGetValue(NameKey.Normalize(name), out var found))
        {
            if (country is not null && found.Country is null && !found.IsCountry && found != country) found.Country = country;
            return found;
        }
        return Add(kind, name, isCountry: false, country, kind == LookupKind.Competition ? "competition" : "team");
    }

    private LookupValue Add(LookupKind kind, string name, bool isCountry, LookupValue? country, string what)
    {
        name = Cut(name, 120)!;
        var value = new LookupValue { Kind = kind, Value = name, IsCountry = isCountry, Country = country, SortOrder = _nextSort[kind]++ };
        db.Lookups.Add(value);
        _lookups[kind][NameKey.Normalize(name)] = value;
        log.Add($"New {what} \"{name}\"{(country is null ? "" : $" ({country.Value})")}.");
        return value;
    }

    private static string? Cut(string? s, int max) => s is null || s.Length <= max ? s : s[..max];
}
