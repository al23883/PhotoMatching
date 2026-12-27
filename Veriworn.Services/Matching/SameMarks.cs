using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;

namespace Veriworn.Services.Matching;

/// <summary>
/// Spots one mark recorded as several details. The AI sometimes records one mud smear as "the smear", "its lower end" and
/// "the whole patch", which would then count as three matching features. Two marks of the same kind are the same one when
/// their boxes cover the same spot, on the shirt's own photo or on most match photos. Only marks and damage are joined:
/// neighbouring places in a random pattern are separate evidence even when their boxes touch.
/// </summary>
public static class SameMarks
{
    /// <summary>More than this much of the smaller box has to lie inside the other: half in and half out is two marks side by side.</summary>
    private const double Overlap = 0.5;
    /// <summary>A box this many times the size of the other covers an area, not a mark, so it joins nothing.</summary>
    private const double TooWide = 8;

    /// <summary>
    /// Works out which details are one mark, from every photo of a run, and which finding speaks for it in each photo:
    /// the one the examiner answered, else the AI's clearest match. Sets <see cref="ShirtFeature.MarkId"/> and
    /// <see cref="FeatureFinding.SameMarkAs"/>, which are never saved.
    /// </summary>
    public static void Link(IEnumerable<Comparison> comparisons, IReadOnlyDictionary<int, ShirtFeature> features)
    {
        var photos = comparisons.Select(c => c.Findings.Where(f => f.ShirtFeatureId is { } id && features.ContainsKey(id)).ToList()).ToList();
        var marks = photos.SelectMany(p => p).Select(f => features[f.ShirtFeatureId!.Value]).DistinctBy(f => f.Id)
            .Where(f => IsMark(FeatureAreas.Of(f))).OrderBy(f => f.Id).ToList();
        var lead = marks.ToDictionary(f => f.Id, f => f.Id);
        int Lead(int id) => lead[id] == id ? id : Lead(lead[id]);
        for (var i = 0; i < marks.Count; i++)
            for (var j = i + 1; j < marks.Count; j++)
            {
                var (a, b) = (marks[i], marks[j]);
                if (FeatureAreas.Of(a) != FeatureAreas.Of(b)) continue;
                if (!Same(a, b, photos)) continue;
                var (x, y) = (Lead(a.Id), Lead(b.Id));
                // A third detail that covers both never joins two marks your own photo shows apart.
                if (marks.Any(m => Lead(m.Id) == x && marks.Any(n => Lead(n.Id) == y && Apart(m, n)))) continue;
                lead[Math.Max(x, y)] = Math.Min(x, y);
            }
        foreach (var f in marks) f.MarkId = Lead(f.Id);

        foreach (var photo in photos)
            foreach (var mark in photo.GroupBy(f => features[f.ShirtFeatureId!.Value].Mark))
            {
                // Changing an answer never changes which finding speaks: it is chosen by whether it was answered, not how.
                var speaks = mark.OrderByDescending(f => f.ExaminerAnswer is not null || f.Rejected)
                    .ThenByDescending(f => FeatureAreas.Answer(f.Result, f.Certainty) == FeatureAnswer.Match)
                    .ThenByDescending(f => f.MatchBox is not null)
                    .ThenByDescending(f => f.Certainty == "High")
                    .ThenBy(f => f.ShirtFeatureId).First();
                foreach (var f in mark) f.SameMarkAs = f == speaks ? null : speaks.ShirtFeatureId;
            }
    }

    /// <summary>On one photo of your shirt, in two places that don't touch: two marks.</summary>
    private static bool Apart(ShirtFeature a, ShirtFeature b) =>
        OnePhoto(a, b) && Boxes.Parse(a.RefBox) is { } x && Boxes.Parse(b.RefBox) is { } y && Shared(x, y) == 0;
    private static bool OnePhoto(ShirtFeature a, ShirtFeature b) => a.RefImageId is not null && a.RefImageId == b.RefImageId;

    /// <summary>
    /// On one photo of your shirt, boxes that cover each other are one mark. Otherwise most of the match photos that place
    /// both have to put them on the same spot, as one roughly drawn box shouldn't join two marks.
    /// </summary>
    private static bool Same(ShirtFeature a, ShirtFeature b, List<List<FeatureFinding>> photos)
    {
        if (OnePhoto(a, b) && SameSpot(a.RefBox, b.RefBox)) return true;
        var placed = photos.Select(p => (A: BoxOf(p, a.Id), B: BoxOf(p, b.Id))).Where(p => p.A is not null && p.B is not null).ToList();
        return placed.Count(p => SameSpot(p.A, p.B)) * 2 > placed.Count;
    }

    private static bool IsMark(FeatureArea a) =>
        a is FeatureArea.MudAndStains or FeatureArea.RipsPullsAndHoles or FeatureArea.DamagedOrPeelingPrint;

    private static string? BoxOf(List<FeatureFinding> photo, int featureId) => photo.FirstOrDefault(f => f.ShirtFeatureId == featureId)?.MatchBox;

    internal static bool SameSpot(string? one, string? other)
    {
        if (Boxes.Parse(one) is not { } a || Boxes.Parse(other) is not { } b) return false;
        double small = Math.Min(a[2] * a[3], b[2] * b[3]), large = Math.Max(a[2] * a[3], b[2] * b[3]);
        return Shared(a, b) > small * Overlap && large < small * TooWide;
    }

    /// <summary>The area two boxes share.</summary>
    private static double Shared(int[] a, int[] b) =>
        (double)Math.Max(0, Math.Min(a[0] + a[2], b[0] + b[2]) - Math.Max(a[0], b[0])) * Math.Max(0, Math.Min(a[1] + a[3], b[1] + b[3]) - Math.Max(a[1], b[1]));
}
