using Microsoft.Extensions.Configuration;
using Veriworn.Mws;
using Veriworn.SizeScraper;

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
// Never faster than a few seconds a request, whatever was asked for.

Console.OutputEncoding = System.Text.Encoding.UTF8;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; Console.WriteLine("Stopping after the current request..."); stop.Cancel(); };

return await new ScraperCommand(Console.Out, Console.Error, ScraperCommand.SqlServer, (db, options) => new SizeSpider(db, options)).RunAsync(args, config, stop.Token);
