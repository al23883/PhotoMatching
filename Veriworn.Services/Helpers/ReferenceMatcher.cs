using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;

namespace Veriworn.Services.Helpers;

/// <summary>
/// Finds the reference value (country, team, competition, manufacturer or kit type) a written name means. The MSW import
/// and photo matching both use it, so they agree on what "Spurs" or "Man Utd" is. Tries, in order:
/// <list type="number">
/// <item>the value's own name, ignoring case, accents and extra spaces (<see cref="NameKey.Normalize"/>);</item>
/// <item>its aliases, the same way;</item>
/// <item>names and aliases by their loose key (<see cref="NameKey.Loose"/>: "Arsenal FC" for "Arsenal"), only when
/// exactly one value fits, so a loose match never guesses between two.</item>
/// </list>
/// Values are held in memory: load once with <see cref="LoadAsync"/>, and <see cref="Add(Team)"/> (and the other
/// overloads) any created afterwards so later names find them.
/// </summary>
public sealed class ReferenceMatcher
{
    private readonly NameIndex<Country> _countries = new();
    private readonly NameIndex<Team> _teams = new();
    private readonly NameIndex<Competition> _competitions = new();
    private readonly NameIndex<Manufacturer> _manufacturers = new();
    private readonly NameIndex<KitType> _kitTypes = new();

    public ReferenceMatcher(IEnumerable<Country> countries, IEnumerable<Team> teams, IEnumerable<Competition> competitions,
        IEnumerable<Manufacturer> manufacturers, IEnumerable<KitType> kitTypes)
    {
        foreach (var x in countries) Add(x);
        foreach (var x in teams) Add(x);
        foreach (var x in competitions) Add(x);
        foreach (var x in manufacturers) Add(x);
        foreach (var x in kitTypes) Add(x);
    }

    /// <summary>Loads every value with its aliases. They are tracked by <paramref name="db"/>, so new rows can point at them.</summary>
    public static async Task<ReferenceMatcher> LoadAsync(VeriwornDbContext db, CancellationToken ct = default) => new(
        await db.Countries.Include(x => x.Aliases).OrderBy(x => x.SortOrder).ThenBy(x => x.CountryId).ToListAsync(ct),
        await db.Teams.Include(x => x.Aliases).OrderBy(x => x.SortOrder).ThenBy(x => x.TeamId).ToListAsync(ct),
        await db.Competitions.Include(x => x.Aliases).OrderBy(x => x.SortOrder).ThenBy(x => x.CompetitionId).ToListAsync(ct),
        await db.Manufacturers.Include(x => x.Aliases).OrderBy(x => x.SortOrder).ThenBy(x => x.ManufacturerId).ToListAsync(ct),
        await db.KitTypes.Include(x => x.Aliases).OrderBy(x => x.SortOrder).ThenBy(x => x.KitTypeId).ToListAsync(ct));

    public Country? Country(string? name) => _countries.Find(name);

    /// <summary>A team. <paramref name="national"/> limits it to national teams (true) or clubs (false); null takes either.</summary>
    public Team? Team(string? name, bool? national = null) =>
        _teams.Find(name, national is null ? null : t => t.IsNational == national);

    public Competition? Competition(string? name) => _competitions.Find(name);
    public Manufacturer? Manufacturer(string? name) => _manufacturers.Find(name);
    public KitType? KitType(string? name) => _kitTypes.Find(name);

    public void Add(Country x) => _countries.Add(x, x.Name, x.Aliases.Select(a => a.Name));
    public void Add(Team x) => _teams.Add(x, x.Name, x.Aliases.Select(a => a.Name));
    public void Add(Competition x) => _competitions.Add(x, x.Name, x.Aliases.Select(a => a.Name));
    public void Add(Manufacturer x) => _manufacturers.Add(x, x.Name, x.Aliases.Select(a => a.Name));
    public void Add(KitType x) => _kitTypes.Add(x, x.Name, x.Aliases.Select(a => a.Name));
}
