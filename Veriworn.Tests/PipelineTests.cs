using System.Threading.Channels;
using Veriworn.Core.Models;
using Veriworn.Services.Investigations;

namespace Veriworn.Tests;

/// <summary>Comparing candidates while the scans that find them are still running.</summary>
public class PipelineTests
{
    [Fact]
    public async Task Candidates_are_worked_on_before_the_last_one_has_arrived()
    {
        var found = Channel.CreateUnbounded<int>();
        var started = new List<int>();
        var secondStarted = new TaskCompletionSource();
        var work = InvestigationRunner.WarmThenParallelAsync(found.Reader.ReadAllAsync(), 4, CancellationToken.None, async (n, _) =>
        {
            lock (started) started.Add(n);
            if (n == 2) secondStarted.TrySetResult();
            await Task.Delay(10);
        });

        found.Writer.TryWrite(1);
        found.Writer.TryWrite(2);
        // The "scan" is still going (the channel is open), yet the second candidate is already being compared.
        await secondStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False(work.IsCompleted);

        found.Writer.TryWrite(3);
        found.Writer.TryComplete();
        await work.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal([1, 2, 3], started.Order());
    }

    [Fact]
    public async Task The_first_candidate_runs_alone_to_write_the_prompt_cache()
    {
        var running = 0;
        var peakWhileFirst = 0;
        var firstDone = false;
        await InvestigationRunner.WarmThenParallelAsync(InvestigationRunner.AsAsync(Enumerable.Range(1, 8)), 4, CancellationToken.None, async (n, _) =>
        {
            var now = Interlocked.Increment(ref running);
            if (!firstDone) peakWhileFirst = Math.Max(peakWhileFirst, now);
            await Task.Delay(20);
            if (n == 1) firstDone = true;
            Interlocked.Decrement(ref running);
        });
        Assert.Equal(1, peakWhileFirst);
    }

    [Fact]
    public async Task Nothing_to_compare_finishes_at_once()
    {
        var calls = 0;
        await InvestigationRunner.WarmThenParallelAsync(InvestigationRunner.AsAsync(Array.Empty<int>()), 4, CancellationToken.None,
            (_, _) => { calls++; return ValueTask.CompletedTask; });
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Progress_shows_both_stages_while_scanning_and_comparisons_after()
    {
        var run = new InvestigationRun { ScannedImages = 40, TotalImages = 100, FailedScans = 2, CandidateCount = 6, ComparedCount = 3 };
        Assert.Equal("Scanned 40/100 photos (2 could not be read) · compared 3/6 candidates", InvestigationRunner.Progress(run, scanning: true));
        Assert.Equal("Compared 3/6 candidates", InvestigationRunner.Progress(run, scanning: false));
        Assert.Equal("Scanned 0/100 photos · no candidates yet",
            InvestigationRunner.Progress(new InvestigationRun { TotalImages = 100 }, scanning: true));
    }
}
