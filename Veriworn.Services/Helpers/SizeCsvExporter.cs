using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Models;

namespace Veriworn.Services.Helpers;

/// <summary>Writes player shirt-size records as CSV (UTF-8 with a byte-order mark, so Excel shows accents), joined to player, team, competition and source.</summary>
public static class SizeCsvExporter
{
    public static readonly string[] Columns =
        ["Player", "Size", "Team", "TeamCountry", "Competition", "Stage", "Season", "Game", "Date", "Source", "SourceUrl", "SourceKey", "UpdatedUtc"];

    public static async Task<int> WriteAsync(IQueryable<PlayerShirtSize> records, Stream output, CancellationToken ct)
    {
        await using var w = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true);
        await w.WriteLineAsync(string.Join(',', Columns));
        var count = 0;
        var rows = records.AsNoTracking().OrderBy(s => s.Player.Name).ThenBy(s => s.Date).Select(s => new
        {
            Player = s.Player.Name, s.Size,
            Team = s.Team != null ? s.Team.Value : null,
            TeamCountry = s.Team != null && s.Team.Country != null ? s.Team.Country.Value : null,
            Competition = s.Competition != null ? s.Competition.Value : null,
            s.Stage, s.Season, s.Game, s.Date, Source = s.Source.Name, s.SourceUrl, s.SourceKey, s.UpdatedUtc,
        }).AsAsyncEnumerable();
        await foreach (var r in rows.WithCancellation(ct))
        {
            await w.WriteLineAsync(string.Join(',', new[]
            {
                r.Player, r.Size, r.Team, r.TeamCountry, r.Competition, r.Stage, r.Season, r.Game,
                r.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), r.Source, r.SourceUrl, r.SourceKey,
                r.UpdatedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            }.Select(Escape)));
            count++;
        }
        return count;
    }

    /// <summary>Quotes a field that holds a comma, quote or line break; a leading =, +, - or @ is prefixed with ' so spreadsheets don't run it as a formula.</summary>
    private static string Escape(string? v)
    {
        if (string.IsNullOrEmpty(v)) return "";
        if (v[0] is '=' or '+' or '-' or '@') v = "'" + v;
        return v.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
    }
}
