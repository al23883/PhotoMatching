using System.Text.RegularExpressions;
using Wornprint.Core.Domain;
using Wornprint.Core.Matching;
using Wornprint.Core.Vision;

namespace Wornprint.Core.Grading;

/// <summary>One line of the page 1 summary box: always present, never blank (unknown answers read "Not confirmed").</summary>
public sealed record ReportField(string Label, string Value);

/// <summary>A numbered circle on an evidence photo and its one-line caption ("Crest placement: matches").</summary>
/// <param name="MatchBox">The circle on the match-photo crop, in thousandths of the crop.</param>
/// <param name="RefBox">The circle on the customer's-shirt crop, in thousandths of the crop (null when the feature isn't on any of
/// the customer's photos). The crop is the evidence photo's own, or this mark's <paramref name="ShirtCrop"/> when it has one.</param>
/// <param name="Confirmed">A confirmed detail (see <see cref="FeatureAreas.IsConfirmed"/>): always shown on the report.</param>
/// <param name="FeatureId">The shirt feature marked, so a person can move or resize its circle (null on reports issued before it was kept).</param>
/// <param name="ShirtImageId">Set when the feature was found on a different customer photo from the evidence photo's own
/// (say a sponsor close-up): that photo, so the feature is still shown on the customer's shirt.</param>
/// <param name="ShirtCrop">The crop of <paramref name="ShirtImageId"/> around the feature, in thousandths of that photo.</param>
public sealed record EvidenceMark(int Number, FeatureArea Area, bool Matches, string Caption, int[]? MatchBox, int[]? RefBox, bool Confirmed = false,
    int? FeatureId = null, int? ShirtImageId = null, int[]? ShirtCrop = null);

/// <summary>
/// One evidence image: a crop of the customer's shirt and of the match photo, with each feature circled (shown close up, one feature at a time).
/// Crops are boxes in thousandths of each original photo (served by /api/crop). Url: the link entered for the match
/// photo, listed instead of the photos when the report shows links (<see cref="GradingReport.PhotosAsLinks"/>).
/// Result: the photo's comparison result as printed ("Match", "Probable match", "Inconclusive", "Not a match").
/// </summary>
public sealed record EvidencePhoto(
    int ComparisonId, int SourceImageId, int[] MatchCrop, int? ShirtImageId, int[]? ShirtCrop,
    string Game, string? Credit, IReadOnlyList<EvidenceMark> Marks, string? Url = null, string? Result = null);

public enum EvidenceKind
{
    /// <summary>Passed and photo-matched: every matching photo.</summary>
    Matches,
    /// <summary>Not passed: up to 3 photos from the claimed game showing why it doesn't match.</summary>
    Contradictions,
    /// <summary>No photos to show (no photo match, or not passed for reasons the photos don't show).</summary>
    None,
}

/// <summary>
/// The report of spec section 5, as data: the same fields, the same order and the same wording every time. Every
/// piece of text is fixed wording with placeholders filled in; nothing here is written freely, by a person or the AI.
/// </summary>
public sealed record GradingReport(
    // Page 1
    string? Grade,
    string? GradeName,
    bool? Passed,
    IReadOnlyList<ReportField> Summary,
    string Sentence,
    string? SignatureLine,
    IReadOnlyList<string> KeyEvidence,
    // Page 2
    EvidenceKind EvidenceKind,
    string EvidenceIntro,
    IReadOnlyList<EvidencePhoto> Evidence,
    // Page 3
    IReadOnlyList<string> ProvenanceNotes,
    IReadOnlyList<string> KnownDifferences,
    IReadOnlyList<string> HowItWorks,
    // Cost tracking (spec section 7)
    int ImagesAnalysed,
    int ImagesLicensed,
    // The kind of report, and the line shown in the grade box: "Grade 10★ · Signature: Authentic", kept separate.
    ReportService Kind = ReportService.Full,
    string? Headline = null,
    string? Signature = null,
    // Page 2 lists each photo's link instead of showing the photos (the shirt's report setting).
    bool PhotosAsLinks = false);

/// <summary>Everything a report is built from. Comparisons must include their findings and their sighting's photo.</summary>
public sealed record GradingReportInput(
    Shirt Shirt,
    GradingAnswers Answers,
    GradeOutcome Outcome,
    IReadOnlyList<GameScore> Games,
    IReadOnlyList<Comparison> Comparisons,
    IReadOnlyDictionary<int, ShirtFeature> Features,
    int ImagesAnalysed,
    string? Reference,
    string? AuthenticatedBy,
    DateTime? IssuedUtc,
    string? VerifyUrl,
    string? CompanyName = null);

/// <summary>Builds the fixed report (spec sections 5 and 6) from the grade and its evidence.</summary>
public static class GradingReportBuilder
{
    public const string NotConfirmed = "Not confirmed";
    /// <summary>The most photos shown from a game that contradicts the shirt (matching photos are all shown).</summary>
    public const int MaxEvidencePhotos = 3;
    public const int MaxKeyEvidence = 3;

    /// <summary>"How it works": the same sentences on every report.</summary>
    public static readonly IReadOnlyList<string> HowItWorks =
    [
        "Your shirt was inspected in person and photographed, and the details that make it unique were recorded: print placement, fabric pattern, damage and match marks.",
        "Match photos were compared with your shirt feature by feature, and each feature was recorded as matches, does not match or can't be seen.",
        "The grade comes only from those results and the inspection answers, using fixed rules that are the same for every shirt.",
        "Every report is checked and signed by a named authenticator before it is issued.",
    ];

    public static GradingReport Build(GradingReportInput i)
    {
        var o = i.Outcome;
        var a = i.Answers;
        var s = i.Shirt;
        if (a.Service == ReportService.QuickOpinion) return BuildQuickOpinion(i);
        var signature = SignatureCheck.Of(a);

        // The photos the result rests on (they drive the key evidence), then every other photo compared: all are shown.
        var evidence = SelectEvidence(i, out var kind);
        var shown = AllPhotos(i, evidence);
        var games = i.Comparisons.Select(c => c.Sighting?.SourceImage).Where(x => x is not null)
            .Select(x => GameKey(x!)).Distinct().Count();

        var summary = new List<ReportField>
        {
            new("Grade", o.Grade is { } g ? Grades.Label(g) : NotConfirmed),
            new("Signature", GradeWording.SignatureLabel(signature)),
            new("Result", o.Passed is { } p ? (p ? "Passed" : "Not passed") : NotConfirmed),
            new("Photo match", GradeWording.PhotoMatchLabel(o.PhotoMatch, o.MatchedGame?.PhotosCombined)),
            new("Match worn", MatchWorn(o.Grade)),
            new("Washed", a.Washed is { } w ? (w ? "Yes" : "No") : NotConfirmed),
            new("Provenance", a.ProvenanceDocuments.Count > 0 ? "Documented" : "Not documented"),
            new("Alterations", a.Alterations.Count > 0 ? "Disclosed (listed in notes)" : "None found"),
            // Every shirt for a full report is sent in and handled, never judged from photos alone.
            new(InspectedLabel(i.CompanyName), "Yes"),
            new("Player", Or(s.PlayerName ?? s.NameOnBack)),
            new("Club or country", Or(s.Club)),
            new("Season", Or(s.Season)),
            new("Kit", Kit(s.KitType)),
            new("Sleeve", s.SleeveLength is "Short" or "Long" ? s.SleeveLength : NotConfirmed),
            new("Manufacturer", Or(s.Manufacturer)),
            new("Size", Or(a.Size)),
            new("Name and number on back", Or(string.Join(" ", new[] { s.NameOnBack, s.SquadNumber }.Where(x => !string.IsNullOrWhiteSpace(x))))),
            new("Competition", Or(a.Competition)),
            new("Matched game", (o.MatchedGame?.EventName is { Length: > 0 } game ? game : o.MatchedGame is { } mg && GradeEngine.SameGame(a.DeclaredGame, mg.Game) ? mg.Game : "None")
                + (o.AlsoMatched is { Count: > 0 } also ? $" (also {Join(also.Select(g => g.EventName ?? g.Game).ToList())})" : "")),
            new("Match date", o.MatchedGame?.EventDate is { } d ? d.ToString("d MMMM yyyy")
                : o.MatchedGame is { } md && GradeEngine.SameGame(a.DeclaredGame, md.Game) && DateOnly.TryParseExact(a.DeclaredGameDate, "yyyy-MM-dd", out var dd) ? dd.ToString("d MMMM yyyy") : "None"),
            new("Games checked", $"{games} game{(games == 1 ? "" : "s")}, {i.ImagesAnalysed} photo{(i.ImagesAnalysed == 1 ? "" : "s")}"),
            new("Report reference", Or(i.Reference, "Assigned when issued")),
            new("Verify online", Or(i.VerifyUrl, "Available once issued")),
            new("Authenticated by", AuthenticatedBy(i, signature)),
            new("Date issued", i.IssuedUtc is { } issued ? issued.ToString("d MMMM yyyy") : "Not yet issued"),
        };

        var notes = new List<string>();
        if (a.ProvenanceDocuments.Count > 0)
            notes.Add("Documents supplied: " + string.Join(", ", a.ProvenanceDocuments.Select(DocumentLabel)) + ".");
        else
            notes.Add("No provenance documents were supplied. A customer's account alone is not documented provenance.");
        if (a.ProvenanceLinksGame && !string.IsNullOrWhiteSpace(a.ProvenanceGame))
            notes.Add($"The documents link your shirt to {a.ProvenanceGame}.");
        if (Sentence(a.ProvenanceNotes) is { } pn) notes.Add(pn);

        var differences = a.Alterations.Select(x => $"Altered after the match: {Clean(x)}.").ToList();
        differences.AddRange(a.Inconsistencies.Select(x => $"Does not fit the claim: {Clean(x)}."));
        differences.AddRange(a.PreChecks.Where(pc => pc.Value == YesNoCantTell.No).OrderBy(pc => pc.Key)
            .Select(pc => $"Pre-check not met: {GradeEngine.PreCheckText(pc.Key)}."));

        return new GradingReport(
            o.Grade is { } gg ? Grades.Label(gg) : null,
            o.Grade is { } gn ? Grades.Name(gn, o.MatchedGame?.PhotosCombined) : null,
            o.Passed,
            summary,
            GradeWording.Summary(o, a, s.PlayerName ?? s.NameOnBack, s.Season),
            GradeWording.SignatureLine(signature, Clean(a.SignatureAuthenticator)),
            KeyEvidence(i, evidence).Take(MaxKeyEvidence).ToList(),
            kind,
            EvidenceIntro(kind, o.Passed, shown.Count, s.ReportPhotosAsLinks),
            shown,
            notes,
            differences,
            HowItWorks,
            i.ImagesAnalysed,
            // Photos listed as links aren't reproduced, so there is nothing to license.
            s.ReportPhotosAsLinks ? 0 : shown.Count,
            ReportService.Full,
            Headline(o.Grade is { } hg ? $"Grade {Grades.Label(hg)}" : "Not graded", signature),
            GradeWording.SignatureLabel(signature),
            s.ReportPhotosAsLinks);
    }

    /// <summary>"Grade 10★ · Signature: Authentic": the signature result beside the grade, never part of it.</summary>
    public static string Headline(string left, SignatureResult signature) =>
        signature == SignatureResult.NoSignature ? left : $"{left} · Signature: {GradeWording.SignatureLabel(signature)}";

    /// <summary>"Physically inspected by Iconic": the summary row saying the shirt itself was handled, not just its photos.</summary>
    public static string InspectedLabel(string? company) =>
        string.IsNullOrWhiteSpace(company) ? "Physically inspected in person" : $"Physically inspected by {company.Trim()}";

    private static string AuthenticatedBy(GradingReportInput i, SignatureResult signature)
    {
        var by = Or(i.AuthenticatedBy, "Not yet signed");
        return SignatureCheck.IsDecision(signature) && Clean(i.Answers.SignatureAuthenticator) is { Length: > 0 } sa
            ? $"{by}. Signature: {sa}"
            : by;
    }

    // ---- the quick opinion --------------------------------------------------------------------

    /// <summary>"How it works" for the quick opinion: the same on every quick opinion.</summary>
    public static readonly IReadOnlyList<string> QuickOpinionHowItWorks =
    [
        "A quick opinion is a photo-only check that your shirt is the correct player-spec version for the claimed player and season.",
        "It gives a written opinion only: Consistent with player spec, or Concerns found. It gives no grade and no certificate of authenticity, and no match photos are searched.",
        "Your shirt can be upgraded to full authentication at any time, which adds photo matching and a grade.",
    ];

    public static string QuickOpinionLabel(QuickOpinionResult? r) => r switch
    {
        QuickOpinionResult.ConsistentWithPlayerSpec => "Consistent with player spec",
        QuickOpinionResult.ConcernsFound => "Concerns found",
        _ => NotConfirmed,
    };

    /// <summary>The quick opinion's fixed sentence.</summary>
    public static string QuickOpinionSentence(GradingAnswers a, Shirt s)
    {
        var player = Or(s.PlayerName ?? s.NameOnBack, "the claimed player");
        var season = Or(s.Season, "the claimed season");
        return a.QuickOpinion switch
        {
            QuickOpinionResult.ConsistentWithPlayerSpec => $"Your shirt is consistent with the player-spec version for {player}, {season}.",
            QuickOpinionResult.ConcernsFound => $"Concerns were found about whether your shirt is the player-spec version for {player}, {season}.",
            _ => "No opinion has been given yet.",
        };
    }

    private static GradingReport BuildQuickOpinion(GradingReportInput i)
    {
        var a = i.Answers;
        var s = i.Shirt;
        var signature = SignatureCheck.Of(a);
        var concerns = a.QuickOpinionConcerns.Select(x => Sentence(x)).OfType<string>().ToList();

        var summary = new List<ReportField>
        {
            new("Service", "Quick opinion"),
            new("Opinion", QuickOpinionLabel(a.QuickOpinion)),
            new("Grade", "Not graded (quick opinion)"),
            new("Signature", GradeWording.SignatureLabel(signature)),
            new("Player", Or(s.PlayerName ?? s.NameOnBack)),
            new("Club or country", Or(s.Club)),
            new("Season", Or(s.Season)),
            new("Kit", Kit(s.KitType)),
            new("Sleeve", s.SleeveLength is "Short" or "Long" ? s.SleeveLength : NotConfirmed),
            new("Manufacturer", Or(s.Manufacturer)),
            new("Size", Or(a.Size)),
            new("Name and number on back", Or(string.Join(" ", new[] { s.NameOnBack, s.SquadNumber }.Where(x => !string.IsNullOrWhiteSpace(x))))),
            new("Report reference", Or(i.Reference, "Assigned when issued")),
            new("Verify online", Or(i.VerifyUrl, "Available once issued")),
            new("Authenticated by", AuthenticatedBy(i, signature)),
            new("Date issued", i.IssuedUtc is { } issued ? issued.ToString("d MMMM yyyy") : "Not yet issued"),
        };

        var sentence = QuickOpinionSentence(a, s);
        var bullets = a.QuickOpinion == QuickOpinionResult.ConcernsFound
            ? concerns.Take(MaxKeyEvidence).ToList()
            : ["Club, season, kit, manufacturer and design checked against the player-spec version.", "Name and number checked against the claimed player."];

        return new GradingReport(
            null, null, null, summary, sentence,
            GradeWording.SignatureLine(signature, Clean(a.SignatureAuthenticator)),
            bullets,
            EvidenceKind.None,
            "A quick opinion uses your shirt's photos only. No match photos are searched or shown.",
            [],
            ["Provenance is not assessed in a quick opinion."],
            concerns,
            QuickOpinionHowItWorks,
            0, 0,
            ReportService.QuickOpinion,
            Headline($"Quick opinion: {QuickOpinionLabel(a.QuickOpinion)}", signature),
            GradeWording.SignatureLabel(signature));
    }

    // ---- page 2: evidence ---------------------------------------------------------------------

    private static List<EvidencePhoto> SelectEvidence(GradingReportInput i, out EvidenceKind kind)
    {
        var byId = i.Comparisons.ToDictionary(c => c.Id);
        var o = i.Outcome;

        if (o.Passed == true && o.MatchedGame is { MatchingComparisonIds: { Count: > 0 } ids })
        {
            kind = EvidenceKind.Matches;
            var photos = ids.Where(byId.ContainsKey).Select(id => byId[id])
                .Select(c => (C: c, Marks: Marks(c, i, matches: true)))
                .OrderByDescending(x => x.Marks.Count).ThenBy(x => x.C.Id)
                .ToList();
            // Every matching photo, the one with the most matching features first, with any detail confirmed not to match.
            return photos.Select(x => Photo(x.C, [.. x.Marks, .. Marks(x.C, i, matches: false).Where(m => m.Confirmed)], i)).ToList();
        }

        if (o.Passed == false)
        {
            // The claimed game first; failing that, any game whose photos contradict the shirt.
            var game = i.Games.FirstOrDefault(g => GradeEngine.SameGame(g.Game, i.Answers.DeclaredGame) && g.Level == GameMatchLevel.Contradicted)
                       ?? i.Games.FirstOrDefault(g => g.Level == GameMatchLevel.Contradicted);
            if (game is { ContradictingComparisonIds: { Count: > 0 } bad })
            {
                kind = EvidenceKind.Contradictions;
                var photos = bad.Where(byId.ContainsKey).Select(id => byId[id])
                    .Select(c => (C: c, Marks: Marks(c, i, matches: false)))
                    .Where(x => x.Marks.Count > 0)
                    .OrderByDescending(x => x.Marks.Count(m => Certainty(x.C, m) == "High")).ThenBy(x => x.C.Id)
                    .ToList();
                // One photo when one clear (High certainty) contradiction is enough; otherwise up to 3.
                var take = photos.Count > 0 && photos[0].Marks.Any(m => Certainty(photos[0].C, m) == "High") ? 1 : MaxEvidencePhotos;
                return Distinct(photos).Take(take)
                    .Select(x => Photo(x.C, [.. x.Marks, .. Marks(x.C, i, matches: true).Where(m => m.Confirmed)], i)).ToList();
            }
        }

        kind = EvidenceKind.None;
        return [];
    }

    private static string? Certainty(Comparison c, EvidenceMark m) =>
        c.Findings.FirstOrDefault(f => f.ShirtFeatureId == m.Number)?.Certainty;

    /// <summary>Leaves out near-identical burst shots: they would show the same moment twice.</summary>
    private static IEnumerable<(Comparison C, List<EvidenceMark> Marks)> Distinct(IEnumerable<(Comparison C, List<EvidenceMark> Marks)> photos)
    {
        var kept = new List<long>();
        foreach (var p in photos)
        {
            if (p.C.Sighting?.SourceImage?.PictureHash is { } h)
            {
                if (kept.Any(k => ImageLoader.HashDistance(k, h) <= GameScorer.BurstDistance)) continue;
                kept.Add(h);
            }
            yield return p;
        }
    }

    /// <summary>
    /// The marks for one photo. Matching photos: every unique feature that matches. Contradicting photos: every
    /// permanent feature that clearly doesn't match. Numbers are filled in by <see cref="Photo"/>; until then the
    /// number holds the feature id.
    /// </summary>
    private static List<EvidenceMark> Marks(Comparison c, GradingReportInput i, bool matches)
    {
        var list = new List<EvidenceMark>();
        foreach (var f in c.Findings)
        {
            if (f.ShirtFeatureId is not { } fid || !i.Features.TryGetValue(fid, out var feature)) continue;
            var area = FeatureAreas.Of(feature);
            var answer = FeatureAreas.AnswerOf(f);
            // Every confirmed detail is shown (details are confirmed by default; the examiner can untick one).
            var confirmed = FeatureAreas.IsConfirmed(f, area);
            if (matches && answer == FeatureAnswer.Match && (confirmed || FeatureAreas.IsUnique(area, i.Shirt.PatternVaries, i.Answers.Washed)))
                list.Add(new EvidenceMark(fid, area, true, GradeWording.Caption(area, true, location: Location(feature)), Boxes.Parse(f.MatchBox), Boxes.Parse(feature.RefBox), confirmed));
            else if (!matches && answer == FeatureAnswer.NoMatch && (confirmed || (area is not FeatureArea.NotCompared && !FeatureAreas.IsMud(area))))
                list.Add(new EvidenceMark(fid, area, false, GradeWording.Caption(area, false, Reason(f.Observation), Location(feature)), Boxes.Parse(f.MatchBox), Boxes.Parse(feature.RefBox), confirmed));
        }
        return list;
    }

    /// <summary>Lays out one evidence photo: crops around the marked features, and the circles moved into crop space.</summary>
    /// <summary>
    /// The photos shown: the chosen evidence first (as chosen), then every other photo the examiner confirmed as a
    /// match, by result and the most features found. A photo not confirmed is never shown, nor one set aside.
    /// Each lists what was found in it: the features that match and the permanent ones that clearly don't.
    /// </summary>
    private static List<EvidencePhoto> AllPhotos(GradingReportInput i, List<EvidencePhoto> chosen)
    {
        var taken = chosen.Select(e => e.ComparisonId).ToHashSet();
        var rest = i.Comparisons
            .Where(c => !taken.Contains(c.Id) && c.SightingConfirmed && c.Sighting?.SourceImage is not null && IsConfirmedMatch(c, i))
            .Select(c => (C: c, Marks: Marks(c, i, matches: true).Concat(Marks(c, i, matches: false)).ToList()))
            .OrderBy(x => (int)x.C.Verdict).ThenByDescending(x => x.Marks.Count).ThenBy(x => x.C.Id)
            .Select(x => Photo(x.C, x.Marks, i));
        var byId = i.Comparisons.ToDictionary(c => c.Id);
        return [.. chosen.Select(e => e with { Result = ResultLabel(byId[e.ComparisonId].Verdict) }), .. rest];
    }

    /// <summary>A photo the examiner confirmed as a match (on the results page, by confirming its game).</summary>
    private static bool IsConfirmedMatch(Comparison c, GradingReportInput i) => c.Review == ReviewStatus.Confirmed;

    private static string ResultLabel(MatchVerdict v) => v switch
    {
        MatchVerdict.Match => "Match",
        MatchVerdict.ProbableMatch => "Probable match",
        MatchVerdict.Inconclusive => "Inconclusive",
        _ => "Not a match",
    };

    /// <summary>The line above the photo evidence.</summary>
    private static string EvidenceIntro(EvidenceKind kind, bool? passed, int photos, bool links)
    {
        if (photos == 0)
            return passed == false ? "No match photos are shown. The details that don't fit are listed in the notes."
                : "No match photo has been found for your shirt yet.";
        var lead = kind switch
        {
            EvidenceKind.Matches => "Every photo confirmed as a match with your shirt.",
            EvidenceKind.Contradictions => "Photos from the claimed game that show why your shirt does not match, then any photo confirmed as a match.",
            _ => "Every photo confirmed as a match with your shirt.",
        };
        return links
            ? $"{lead} Each is listed with its link, its result and the features found in it."
            : $"{lead} Each shows its result; each numbered feature is shown close up on your shirt and on the match photo, circled green where it matches your shirt and red where it does not.";
    }

    private static EvidencePhoto Photo(Comparison c, List<EvidenceMark> marks, GradingReportInput i)
    {
        var image = c.Sighting!.SourceImage!;
        var matchBoxes = marks.Select(m => m.MatchBox).OfType<int[]>().ToList();
        var matchCrop = Crop(matchBoxes, Boxes.Parse(c.Sighting.ShirtBox));

        // The customer's shirt: the reference photo holding most of the marked features.
        var refImage = marks.Select(m => i.Features[m.Number].RefImageId).OfType<int>()
            .GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => (int?)g.Key).FirstOrDefault();
        var refBoxes = marks.Where(m => i.Features[m.Number].RefImageId == refImage).Select(m => m.RefBox).OfType<int[]>().ToList();
        var shirtCrop = refImage is null ? null : Crop(refBoxes, null);

        var captions = DistinctCaptions(marks, i);
        var numbered = marks.Select((m, n) =>
        {
            var onImage = i.Features[m.Number].RefImageId;
            var mark = m with
            {
                Number = n + 1,
                FeatureId = m.Number,
                Caption = $"{n + 1}. {captions[n]}",
                MatchBox = m.MatchBox is { } mb ? Within(mb, matchCrop) : null,
                RefBox = m.RefBox is { } rb && shirtCrop is not null && onImage == refImage ? Within(rb, shirtCrop) : null,
            };
            // Found on another of the customer's photos: that photo, cropped around the feature.
            if (m.RefBox is { } other && onImage is { } otherImage && otherImage != refImage)
            {
                var crop = Crop([other], null);
                mark = mark with { ShirtImageId = otherImage, ShirtCrop = crop, RefBox = Within(other, crop) };
            }
            return mark;
        }).ToList();

        return new EvidencePhoto(c.Id, image.Id, matchCrop, refImage, shirtCrop, image.EventName ?? "Unknown game", image.Credit, numbered, image.Url, ResultLabel(c.Verdict));
    }

    /// <summary>A crop around the given boxes with some margin, or around the fallback (the player's shirt), or the whole photo.</summary>
    internal static int[] Crop(IReadOnlyList<int[]> boxes, int[]? fallback)
    {
        int x0, y0, x1, y1;
        if (boxes.Count > 0)
        {
            x0 = boxes.Min(b => b[0]); y0 = boxes.Min(b => b[1]);
            x1 = boxes.Max(b => b[0] + b[2]); y1 = boxes.Max(b => b[1] + b[3]);
        }
        else if (fallback is { Length: 4 }) { x0 = fallback[0]; y0 = fallback[1]; x1 = fallback[0] + fallback[2]; y1 = fallback[1] + fallback[3]; }
        else return [0, 0, 1000, 1000];

        // Margin: half the size again, at least 60 thousandths each side, so the circles have context around them.
        var mx = Math.Max(60, (x1 - x0) / 2);
        var my = Math.Max(60, (y1 - y0) / 2);
        x0 = Math.Max(0, x0 - mx); y0 = Math.Max(0, y0 - my);
        x1 = Math.Min(1000, x1 + mx); y1 = Math.Min(1000, y1 + my);
        return [x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)];
    }

    /// <summary>A box on the whole photo, re-expressed in thousandths of a crop of it.</summary>
    internal static int[] Within(int[] box, int[] crop)
    {
        double Sx(double v) => (v - crop[0]) * 1000.0 / crop[2];
        double Sy(double v) => (v - crop[1]) * 1000.0 / crop[3];
        var x0 = Math.Clamp(Sx(box[0]), 0, 1000); var y0 = Math.Clamp(Sy(box[1]), 0, 1000);
        var x1 = Math.Clamp(Sx(box[0] + box[2]), 0, 1000); var y1 = Math.Clamp(Sy(box[1] + box[3]), 0, 1000);
        return [(int)Math.Round(x0), (int)Math.Round(y0), Math.Max(1, (int)Math.Round(x1 - x0)), Math.Max(1, (int)Math.Round(y1 - y0))];
    }

    // ---- page 1: key evidence -----------------------------------------------------------------

    private static IEnumerable<string> KeyEvidence(GradingReportInput i, IReadOnlyList<EvidencePhoto> evidence)
    {
        var o = i.Outcome;
        var a = i.Answers;

        if (o.Passed == false)
        {
            foreach (var pc in a.PreChecks.Where(p => p.Value == YesNoCantTell.No).OrderBy(p => p.Key))
                yield return $"Not met: {GradeEngine.PreCheckText(pc.Key)}.";
            foreach (var x in a.Inconsistencies) yield return $"Does not fit the claim: {Clean(x)}.";
            var contradicted = evidence.SelectMany(e => e.Marks).Where(m => !m.Matches).Select(m => FeatureAreas.Label(m.Area).ToLowerInvariant()).Distinct().ToList();
            if (contradicted.Count > 0)
                yield return $"Match photos from {evidence[0].Game} do not match your shirt: {Join(contradicted)}.";
            if (a.Genuine == YesNoCantTell.No) yield return "Your shirt does not appear to be genuine.";
            yield break;
        }

        if (o.MatchedGame is { } game)
        {
            var date = game.EventDate is { } d ? $", {d:d MMMM yyyy}" : "";
            yield return $"Found in {game.PhotosCombined} match photo{(game.PhotosCombined == 1 ? "" : "s")} from {game.EventName ?? game.Game}{date}, with nothing contradicting it.";
            // Every other game it is matched to, straight after (a shirt can be worn in more than one game).
            foreach (var other in o.AlsoMatched ?? [])
                yield return $"Also found in {other.PhotosCombined} match photo{(other.PhotosCombined == 1 ? "" : "s")} from {other.EventName ?? other.Game}" +
                    (other.EventDate is { } od ? $", {od:d MMMM yyyy}." : ".");
            // Each matching feature named by where it is, and the count is the number of features named, so the two
            // always agree. Past MaxNamedFeatures the rest are counted ("and 3 more").
            var named = game.AgreeingFeatureIds.Distinct().Where(i.Features.ContainsKey).Select(id => FeatureName(i.Features[id])).ToList();
            if (named.Count > 0)
            {
                List<string> shown = named.Count <= MaxNamedFeatures ? named : [.. named.Take(MaxNamedFeatures - 1), $"{named.Count - (MaxNamedFeatures - 1)} more"];
                var list = string.Join("; ", shown); // area names hold "and" themselves ("name and number print")
                yield return $"{named.Count} unique feature{(named.Count == 1 ? "" : "s")} match: {list}.";
            }
            if (game.MarksLineUp && a.Washed == false) yield return "Match marks on your unwashed shirt line up with a match photo.";
        }
        if (a.ProvenanceDocuments.Count > 0)
            yield return "Documented provenance: " + Join(a.ProvenanceDocuments.Select(x => DocumentLabel(x).ToLowerInvariant()).ToList()) + ".";
        if (o.MatchedGame is null)
        {
            if (a.Wear == WearEvidence.ClearMatchWear) yield return "Clear match wear was found when your shirt was inspected.";
            else if (a.Wear == WearEvidence.SignsOfWear) yield return "Signs of wear were found when your shirt was inspected.";
            if (a.PlayerSpec == YesNoCantTell.Yes) yield return "Confirmed as a player-spec shirt, correct for the player and season.";
        }
        if (a.Alterations.Count > 0) yield return "Alterations made after the match are listed in the notes.";
    }

    // ---- wording helpers ----------------------------------------------------------------------

    /// <summary>The most features named one by one in the key evidence; any more are counted ("and 3 more").</summary>
    public const int MaxNamedFeatures = 6;

    /// <summary>A feature as named in the key evidence: "fabric pattern, left chest".</summary>
    private static string FeatureName(ShirtFeature f)
    {
        var label = FeatureAreas.Label(FeatureAreas.Of(f)).ToLowerInvariant();
        return Location(f) is { Length: > 0 } where ? $"{label}, {where}" : label;
    }

    // Opening words of a region that are plain positions, written in lower case after the area ("Fabric pattern, left
    // chest"). Anything else (a crest, a sponsor, a brand) keeps its own capitals.
    private static readonly HashSet<string> PositionWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "left", "right", "back", "front", "chest", "upper", "lower", "centre", "center", "middle", "around", "between", "beside",
        "below", "above", "under", "side", "sides", "sleeve", "sleeves", "cuff", "cuffs", "collar", "shoulder", "shoulders", "hem",
        "neck", "waist", "flank", "yoke", "inside", "outside", "top", "bottom", "mid", "near", "on", "across",
    };

    /// <summary>
    /// Where a feature is on the shirt, from its recorded region: "left chest", "back, between name and number". The
    /// first two parts of the region (all of it when <paramref name="full"/>), with "wearer's left" as plain "left".
    /// Empty when no region was recorded.
    /// </summary>
    public static string Location(ShirtFeature f, bool full = false)
    {
        var t = Regex.Replace((f.Region ?? "").Trim().TrimEnd('.'), @"\bwearer['’]?s\s+(left|right)\b", "$1", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\s{2,}", " ");
        if (t.Length == 0) return "";
        if (!full)
        {
            var parts = t.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            t = string.Join(", ", parts.Take(2));
            if (t.Length > 48) t = parts[0];
            if (t.Length > 48) t = t[..Math.Max(1, t.LastIndexOf(' ', 47))].TrimEnd(',', ' ');
        }
        var first = t.Split(' ', 2)[0].TrimEnd(',');
        return PositionWords.Contains(first) ? char.ToLowerInvariant(t[0]) + t[1..] : t;
    }

    /// <summary>
    /// The captions of one photo's marks with no two alike: a repeated caption names its feature's full region, and
    /// if two still read the same they are told apart by a count ("Mud and stains, back (2): matches").
    /// </summary>
    private static List<string> DistinctCaptions(List<EvidenceMark> marks, GradingReportInput i)
    {
        var captions = marks.Select(m => m.Caption).ToList();
        var repeated = captions.GroupBy(c => c).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        for (var k = 0; k < marks.Count; k++)
        {
            if (!repeated.Contains(captions[k])) continue;
            var m = marks[k];
            var reason = m.Caption.IndexOf(" – ", StringComparison.Ordinal) is var at and >= 0 ? m.Caption[(at + 3)..] : null;
            captions[k] = GradeWording.Caption(m.Area, m.Matches, reason, Location(i.Features[m.Number], full: true));
        }
        var seen = new Dictionary<string, int>();
        for (var k = 0; k < captions.Count; k++)
        {
            var n = seen[captions[k]] = seen.GetValueOrDefault(captions[k]) + 1;
            if (n > 1)
            {
                var colon = captions[k].IndexOf(':');
                captions[k] = colon > 0 ? $"{captions[k][..colon]} ({n}){captions[k][colon..]}" : $"{captions[k]} ({n})";
            }
        }
        return captions;
    }

    private static string MatchWorn(Grade? g) => g switch
    {
        >= Grade.G7 => "Yes",
        Grade.G6 => "No",
        _ => NotConfirmed,
    };

    private static string Kit(string? kit) => kit?.Trim().ToLowerInvariant() switch
    {
        null or "" => NotConfirmed,
        var k when k.Contains("home") => "Home",
        var k when k.Contains("away") => "Away",
        var k when k.Contains("third") => "Third",
        var k when k.Contains("gk") || k.Contains("goal") || k.Contains("keeper") => "Goalkeeper",
        _ => "Special",
    };

    public static string DocumentLabel(ProvenanceDocument d) => d switch
    {
        ProvenanceDocument.Letter => "Letter",
        ProvenanceDocument.SignedStatement => "Signed statement",
        ProvenanceDocument.ClubOrKitStaffRecord => "Club or kit-staff record",
        ProvenanceDocument.AuctionRecordWithHistory => "Auction record with history",
        _ => "Photo of the player with the shirt",
    };

    private static string GameKey(SourceImage x) => $"{x.EventName}|{x.EventDate}";

    private static string Or(string? value, string fallback = NotConfirmed) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static string Join(IReadOnlyList<string> xs) =>
        xs.Count <= 1 ? string.Concat(xs) : string.Join(", ", xs.Take(xs.Count - 1)) + " and " + xs[^1];

    /// <summary>
    /// The short reason after "does not match –": the first sentence of the comparison's observation, put into the
    /// report's wording (your shirt, never "target" or "reference"; no first person; no percentages).
    /// </summary>
    public static string Reason(string? observation)
    {
        var text = Clean(observation);
        var end = text.IndexOfAny(['.', ';']);
        if (end > 0) text = text[..end];
        text = text.TrimEnd(' ', ',');
        if (text.Length > 140) text = text[..137].TrimEnd() + "...";
        text = text.Length > 0 ? char.ToLowerInvariant(text[0]) + text[1..] : "it differs from your shirt";
        return text;
    }

    /// <summary>Outside text as a sentence of the report: cleaned, capitalised, full stop at the end (null when empty).</summary>
    public static string? Sentence(string? text)
    {
        var t = Clean(text);
        return t.Length == 0 ? null : char.ToUpperInvariant(t[0]) + t[1..] + ".";
    }

    /// <summary>Puts any outside text (observations, examiner notes) into the report's wording rules.</summary>
    public static string Clean(string? text)
    {
        var t = (text ?? "").Trim();
        t = Regex.Replace(t, @"\b(the\s+)?(target|reference)(\s+shirt)?\b", "your shirt", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bI\s+(think|believe|would say|am confident)( that)?\s*", "", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\b(my|our) confidence\b", "the evidence", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @",?\s*(about\s+|around\s+)?\d+(\.\d+)?\s*(%|percent|/\s*100)(\s+(sure|certain|confident|likely))?", "", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\byour shirt shirt\b", "your shirt", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\s+([,.;])", "$1");
        t = Regex.Replace(t, @",\.", ".");
        t = Regex.Replace(t, @"\s{2,}", " ").Trim();
        return t.TrimEnd('.');
    }

    /// <summary>Breaches of the spec's writing rules in a piece of report text (empty when it's clean). Used by tests.</summary>
    public static IReadOnlyList<string> WritingProblems(string text)
    {
        var problems = new List<string>();
        if (Regex.IsMatch(text, @"\b(target|reference)\b", RegexOptions.IgnoreCase)) problems.Add("says target or reference");
        if (Regex.IsMatch(text, @"\b(I|my|I'm|I've)\b")) problems.Add("uses the first person");
        if (Regex.IsMatch(text, @"%|\bpercent\b|/\s*100|out of 100", RegexOptions.IgnoreCase)) problems.Add("gives a percentage or score");
        return problems;
    }
}
