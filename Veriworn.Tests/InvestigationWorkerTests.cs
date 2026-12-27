using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Veriworn.API.Workers;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Interfaces;
using Veriworn.Tests.Support;

namespace Veriworn.Tests;

/// <summary>What happens to analyses the API was in the middle of when it stopped.</summary>
public class InvestigationWorkerTests
{
    [Fact]
    public async Task Interrupted_runs_carry_on_and_old_ones_are_failed()
    {
        await using var b = await Bench.OpenAsync(null, ("Final", "one"), ("Final", "two"), ("Final", "three"));
        var done = (await b.RunAsync()).Int("id");
        int waiting, half, old;
        using (var db = b.Site.Data.Open())
        {
            InvestigationRun Run(RunStatus status, DateTime? started) => new() { CompanyId = b.Company, ShirtId = b.Shirt, LibraryId = b.Library, Status = status, StartedUtc = started };
            var runs = new[] { Run(RunStatus.Queued, null), Run(RunStatus.Comparing, DateTime.UtcNow.AddHours(-1)), Run(RunStatus.Scanning, DateTime.UtcNow.AddDays(-3)) };
            db.AddRange(runs);
            db.Add(new Shirt { CompanyId = b.Company, Title = "Half studied", FingerprintStatus = FingerprintStatus.Building });
            await db.SaveChangesAsync();
            (waiting, half, old) = (runs[0].Id, runs[1].Id, runs[2].Id);
            // Half way: one photo compared, one only scanned, one whose scan failed.
            var photos = await db.SourceImages.OrderBy(i => i.Id).ToListAsync();
            var features = await db.ShirtFeatures.ToListAsync();
            Sighting Seen(int photo) => new() { RunId = half, SourceImageId = photos[photo].Id, IsCandidate = true, ViewAngle = "Front", PositionInFrame = "centre", KitMatchesTarget = "Yes", IdentityMatchesTarget = "Yes" };
            db.Add(new Comparison { Sighting = Seen(0), Findings = [new() { ShirtFeatureId = features[0].Id, Result = FindingResult.Consistent, Certainty = "High" }] });
            db.Add(Seen(1));
            db.AddRange(photos.Select((p, i) => new ImageScan { RunId = half, SourceImageId = p.Id, ContentHash = p.ContentHash, Succeeded = i < 2, Error = i < 2 ? null : "busy" }));
            await db.SaveChangesAsync();
        }
        var queue = Channel.CreateUnbounded<int>();
        var worker = new InvestigationWorker(queue, b.Site.Services.GetRequiredService<IServiceScopeFactory>(), NullLogger<InvestigationWorker>.Instance);
        await worker.StartAsync(CancellationToken.None);
        queue.Writer.TryWrite(99999);   // deleted since: logged, and the worker carries on
        Assert.Equal("Completed", (await b.EndOfAsync(waiting)).Str("status"));
        var resumed = await b.EndOfAsync(half);
        Assert.Equal(("Completed", 3, 3), (resumed.Str("status"), resumed.Int("scannedImages"), resumed.Int("comparedCount")));
        Assert.Equal("Interrupted because the API stopped. Start a new run.", (await b.EndOfAsync(old)).Str("error"));
        Assert.Equal("Completed", (await b.EndOfAsync(done)).Str("status"));
        await worker.StopAsync(CancellationToken.None);
        using var after = b.Site.Data.Open();
        Assert.Equal(FingerprintStatus.Failed, (await after.Shirts.SingleAsync(s => s.Title == "Half studied")).FingerprintStatus);
    }
}
