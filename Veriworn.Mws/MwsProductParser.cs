using System.Text.Json.Nodes;
using Veriworn.Core.Helpers;

namespace Veriworn.Mws;

/// <summary>
/// Reads a product page: finds the product in the page data and takes the player (from the product name, "Thierry Henry |
/// Arsenal"), its details (Size, Team, Match, Stage, League, Season), the fixture date and the team's country. Only
/// football shirts are kept; anything else (rugby shirts, bikes, experiences) comes back with a reason to skip it.
/// </summary>
public static class MwsProductParser
{
    public static (MwsProduct? Product, string? SkipReason) Parse(string html, string url)
    {
        var data = NuxtPayload.FromHtml(html);
        if (data is null) return (null, "no page data found");
        var p = NuxtPayload.Find(data, o => o["details"] is JsonObject && o["slug"] is JsonValue && o["type"] is JsonValue);
        if (p is null) return (null, "no product found in the page data");

        var type = Str(p["type"]) ?? "";
        var sport = Categories(p, "sport").FirstOrDefault();
        var isFootballShirt = type.Contains("football", StringComparison.OrdinalIgnoreCase) && type.Contains("shirt", StringComparison.OrdinalIgnoreCase);
        if (!isFootballShirt) return (null, $"not a football shirt ({(type.Length > 0 ? type : "no type")})");
        if (sport is not null && !sport.Equals("Football", StringComparison.OrdinalIgnoreCase)) return (null, $"sport is {sport}");

        var details = (JsonObject)p["details"]!;
        var size = Detail(details, "Size");
        if (size is null) return (null, "no size given");

        var name = Str(p["name"]) ?? Str(p["canonicalName"]) ?? "";
        var player = Str(p["athleteData"]?["name"]) ?? name.Split('|')[0].Trim();
        if (player.Length == 0) player = Detail(details, "Player") ?? "";
        if (player.Length == 0) return (null, "no player named");

        var fixture = p["fixtureData"] as JsonObject;
        var team = Detail(details, "Team") ?? Categories(p, "team").FirstOrDefault();
        var game = Detail(details, "Match") ?? Str(fixture?["matchName"]);
        var competition = Detail(details, "League") ?? Detail(details, "Competition") ?? Str(fixture?["league"]);
        var season = Detail(details, "Season") ?? Str(fixture?["season"]);
        var dateText = Str(p["fixtureDate"]) ?? Str(fixture?["date"]);
        DateOnly? date = DateTimeOffset.TryParse(dateText, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.AssumeUniversal, out var d) ? DateOnly.FromDateTime(d.UtcDateTime) : null;

        var id = Str(p["id"]) ?? Str(p["slug"]) ?? url;
        return (new MwsProduct(id, url, type, player, size, team, Categories(p, "country").FirstOrDefault(), competition,
            Detail(details, "Stage"), season, game, date), null);
    }

    private static string? Detail(JsonObject details, string key) =>
        details.FirstOrDefault(kv => kv.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Value is { } v ? Str(v) : null;

    /// <summary>Names of the product's categories of one kind (team, country, league, sport), in order, without repeats.</summary>
    private static List<string> Categories(JsonObject p, string kind) => (p["categories"] as JsonArray ?? [])
        .OfType<JsonObject>()
        .Where(c => Str(c["externalReference"]?["type"]) == kind)
        .Select(c => Str(c["canonicalName"]) ?? Str(c["name"]))
        .OfType<string>().Distinct().ToList();

    private static string? Str(JsonNode? node)
    {
        if (node is not JsonValue v || !v.TryGetValue<string>(out var s)) return null;
        s = NameKey.Tidy(s);
        return s.Length == 0 ? null : s;
    }
}
