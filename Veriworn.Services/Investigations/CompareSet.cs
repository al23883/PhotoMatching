using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Vision;

namespace Veriworn.Services.Investigations;

/// <summary>
/// What a match photo showing one side of the shirt is compared with: the features and reference photos of that side,
/// and the start of the request, which is the same for every photo of that side.
/// </summary>
/// <param name="RefImages">The reference photos by zoom name. Names are numbered over all the shirt's photos, so "ref2" is the same photo in every set.</param>
/// <param name="ShowLandmarks">Close-ups around the logo, crest and sponsor are sent: only when a random pattern was recorded there.</param>
internal sealed record CompareSet(CompareSide Side, List<ShirtFeature> Features, List<(string Name, ShirtImage Image)> RefImages,
    InvestigationRunner.AlignmentPlan? Plan, List<VisionPart> Prefix, bool ShowLandmarks = false)
{
    private readonly TaskCompletionSource _warm = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _started;

    /// <summary>The first photo of each side runs before the others of that side, so they can reuse the prompt cache it writes.</summary>
    public async Task WarmFirstAsync(Func<Task> work, CancellationToken ct)
    {
        if (Interlocked.Exchange(ref _started, 1) == 0)
        {
            try { await work(); }
            finally { _warm.TrySetResult(); }
            return;
        }
        await _warm.Task.WaitAsync(ct);
        await work();
    }
}
