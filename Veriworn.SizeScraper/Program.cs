using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Veriworn.Core.Enum;
using Veriworn.Data;
using Veriworn.Mws;
using Veriworn.Services.Helpers;
using Veriworn.Services.Models.Data;

// The shirt-size spider from the command line: reads the football shirts on mws.com (formerly matchwornshirt.com) into
// the Wornprint database, the same way the admin page's Data section does, and exports what it has as CSV.
//
//   dotnet run --project Veriworn.SizeScraper                       carry on from the checkpoint
//   dotnet run --project Veriworn.SizeScraper -- --max-pages 20     stop after 20 product pages
//   dotnet run --project Veriworn.SizeScraper -- --from-scratch     queue every page again (records are updated, not duplicated)
//   dotnet run --project Veriworn.SizeScraper -- --export sizes.csv write every record to a CSV file and exit
//   Other options: --connection "<connection string>", --min-delay <seconds>, --max-delay <seconds>
//
// Ctrl+C stops after the request in flight; the next run carries on where it stopped. The connection string comes from
// --connection, else the ConnectionStrings__Default environment variable, else appsettings.json. Spider settings can also
// be set in the "SizeSpider" section of appsettings.json. The database must be up to date (start the API once).

Console.OutputEncoding = System.Text.Encoding.UTF8;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();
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
            case "--max-pages": options.MaxPages = int.Parse(Next()); break;
            case "--min-delay": options.MinDelaySeconds = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
            case "--max-delay": options.MaxDelaySeconds = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture); break;
            case "--connection": connection = Next(); break;
            case "--export": export = Next(); break;
            default:
                Console.WriteLine("Usage: Veriworn.SizeScraper [--max-pages N] [--from-scratch] [--min-delay S] [--max-delay S] [--connection CS]");
                Console.WriteLine("       Veriworn.SizeScraper --export sizes.csv [--connection CS]");
                return args[i] is "-h" or "--help" ? 0 : 2;
        }
    }
    catch (Exception ex) when (ex is ArgumentException or FormatException)
    {
        Console.Error.WriteLine(ex.Message);
        return 2;
    }
}
// Never faster than a few seconds a request, whatever was asked for.
options.MinDelaySeconds = Math.Max(3, options.MinDelaySeconds);
options.MaxDelaySeconds = Math.Max(options.MinDelaySeconds, options.MaxDelaySeconds);
if (string.IsNullOrWhiteSpace(connection)) { Console.Error.WriteLine("No connection string. Pass --connection or set ConnectionStrings__Default."); return 2; }

await using var db = new VeriwornDbContext(new DbContextOptionsBuilder<VeriwornDbContext>().UseSqlServer(connection).Options);
var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
if (pending.Count > 0)
{
    Console.Error.WriteLine($"The database is not up to date ({pending.Count} migration(s) pending, e.g. {pending[^1]}). Start the API once, or run `dotnet ef database update`.");
    return 1;
}

if (export is not null)
{
    await using var file = File.Create(export);
    var count = await SizeCsvExporter.WriteAsync(db.PlayerShirtSizes, file, CancellationToken.None);
    Console.WriteLine($"Wrote {count} records to {Path.GetFullPath(export)}.");
    return 0;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    Console.WriteLine("Stopping after the current request...");
    cts.Cancel();
};

var run = await new SizeSpider(db, options).RunAsync(fromScratch, $"{Environment.UserName} (console)", cts.Token, Console.WriteLine);
if (run is null)
{
    Console.Error.WriteLine("The spider is already running (in the API or another console). Stop it there first.");
    return 1;
}
Console.WriteLine($"Run #{run.RunId}: {run.Status}. {run.PagesFetched} pages fetched, {run.RecordsAdded} records added, {run.RecordsUpdated} updated, "
    + $"{run.RecordsUnchanged} unchanged, {run.PagesSkipped} skipped, {run.PagesFailed} failed. {run.PagesFinished}/{run.PagesTotal} pages done in all.");
return run.Status is ScrapeRunStatus.Completed or ScrapeRunStatus.Stopped ? 0 : 1;
