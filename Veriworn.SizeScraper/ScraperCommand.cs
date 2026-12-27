using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Mws;
using Veriworn.Services.Helpers;
using Veriworn.Services.Models.Data;

namespace Veriworn.SizeScraper;

/// <summary>What the console app does with its arguments (see Program.cs). Returns the exit code: 0 done, 1 failed, 2 used wrongly.</summary>
public sealed class ScraperCommand(TextWriter output, TextWriter error, Func<string, VeriwornDbContext> open, Func<VeriwornDbContext, SpiderOptions, SizeSpider> spider)
{
    public static VeriwornDbContext SqlServer(string connection) =>
        new(new DbContextOptionsBuilder<VeriwornDbContext>().UseSqlServer(connection).Options);

    public async Task<int> RunAsync(string[] args, IConfiguration config, CancellationToken ct)
    {
        var options = config.GetSection(SpiderOptions.Section).Get<SpiderOptions>() ?? new SpiderOptions();
        var connection = config.GetConnectionString("Default");
        string? export = null;
        var fromScratch = false;

        for (var i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value.");
            try
            {
                switch (args[i])
                {
                    case "--from-scratch": fromScratch = true; break;
                    case "--max-pages": options.MaxPages = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--min-delay": options.MinDelaySeconds = double.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--max-delay": options.MaxDelaySeconds = double.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--connection": connection = Next(); break;
                    case "--export": export = Next(); break;
                    default:
                        output.WriteLine("Usage: Veriworn.SizeScraper [--max-pages N] [--from-scratch] [--min-delay S] [--max-delay S] [--connection CS]");
                        output.WriteLine("       Veriworn.SizeScraper --export sizes.csv [--connection CS]");
                        return args[i] is "-h" or "--help" ? 0 : 2;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                error.WriteLine(ex.Message);
                return 2;
            }
        }

        // Never faster than a few seconds a request, whatever was asked for.
        options.MinDelaySeconds = Math.Max(3, options.MinDelaySeconds);
        options.MaxDelaySeconds = Math.Max(options.MinDelaySeconds, options.MaxDelaySeconds);

        if (string.IsNullOrWhiteSpace(connection))
        {
            error.WriteLine("No connection string. Pass --connection or set ConnectionStrings__Default.");
            return 2;
        }

        await using var db = open(connection);
        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        if (pending.Count > 0)
        {
            error.WriteLine($"The database is not up to date ({pending.Count} migration(s) pending, e.g. {pending[^1]}). Start the API once, or run `dotnet ef database update`.");
            return 1;
        }

        if (export is not null) return await ExportAsync(db, export, ct);

        var run = await spider(db, options).RunAsync(fromScratch, $"{Environment.UserName} (console)", ct, output.WriteLine);
        if (run is null)
        {
            error.WriteLine("The spider is already running (in the API or another console). Stop it there first.");
            return 1;
        }
        output.WriteLine($"Run #{run.RunId}: {run.Status}. {run.PagesFetched} pages fetched, {run.RecordsAdded} records added, {run.RecordsUpdated} updated, "
            + $"{run.RecordsUnchanged} unchanged, {run.PagesSkipped} skipped, {run.PagesFailed} failed. {run.PagesFinished}/{run.PagesTotal} pages done in all.");
        return run.Status is ScrapeRunStatus.Completed or ScrapeRunStatus.Stopped ? 0 : 1;
    }

    private async Task<int> ExportAsync(VeriwornDbContext db, string path, CancellationToken ct)
    {
        await using var file = File.Create(path);
        var count = await SizeCsvExporter.WriteAsync(db.PlayerShirtSizes, file, ct);
        output.WriteLine($"Wrote {count} records to {Path.GetFullPath(path)}.");
        return 0;
    }
}
