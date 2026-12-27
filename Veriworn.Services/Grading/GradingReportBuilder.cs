using System.Text.RegularExpressions;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Services.Imaging;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Grading;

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
        "Every report is checked and signed by a named authenticator before it is issued. Only shirts that pass are graded and given a report.",
    ];

    /// <summary>"How it works" for a shirt graded by hand: the same on each of them.</summary>
    public static readonly IReadOnlyList<string> ManualHowItWorks =
    [
        "Your shirt was inspected in person and photographed, and the details that make it unique were recorded.",
        "It was not compared with match photos, so this report does not claim a photo match.",
        "The grade was set by a named authenticator from the inspection and the evidence supplied. What it is based on is written in the report.",
        "Every report is checked and signed by a named authenticator before it is issued. Only shirts that pass are graded and given a report.",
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

        var sigOnly = a.Service == ReportService.SignatureOnly;
        var matchedGames = o.MatchedGame is null ? 0 : 1 + (o.AlsoMatched?.Count ?? 0);
        var player = Or(s.PlayerName ?? s.NameOnBack);
        var nameNumber = Or(string.Join(" ", new[] { s.NameOnBack, s.SquadNumber }.Where(x => !string.IsNullOrWhiteSpace(x))));
        var matchedGame = o.MatchedGame?.EventName is { Length: > 0 } game ? game
            : o.MatchedGame is { } mg && GradeEngine.SameGame(a.DeclaredGame, mg.Game) ? mg.Game : null;
        var matchDate = o.MatchedGame?.EventDate is { } d ? d.ToString("d MMMM yyyy")
            : o.MatchedGame is { } md && GradeEngine.SameGame(a.DeclaredGame, md.Game) && DateOnly.TryParseExact(a.DeclaredGameDate, "yyyy-MM-dd", out var dd) ? dd.ToString("d MMMM yyyy") : null;

        var summary = new List<ReportField>
        {
            // The Result table
            new("Grade", GradeText(o, a)),
            new("Photo match", sigOnly ? "Not checked" : o.Manual ? "No, graded by hand" : GradeWording.PhotoMatchLabel(o.PhotoMatch, o.MatchedGame?.PhotosCombined, matchedGames)),
            new("Washed", sigOnly ? "Not checked" : a.Washed is { } w ? (w ? "Washed" : "Unwashed") : NotConfirmed),
            new("Autograph", Autograph(a, signature)),
            new("Provenance", ProvenanceText(a)),
            new("Alterations", a.Alterations.Count > 0 ? "Disclosed (listed in notes)" : "None found"),
            // Every shirt is sent in and handled, never judged from photos alone.
            new(InspectedLabel(i.CompanyName), "Yes"),
            new("Hologram label", Hologram(i.Reference, a.HologramLocation)),
            // The Shirt table
            new("Player", player),
            new("Club", Or(s.Club)),
            new("Season and kit", string.Join(", ", new[] { string.Join(" ", new[] { Blank(s.Season) ?? "[Season]", Kit(s.KitType) is var k && k != NotConfirmed ? k : null }.OfType<string>()),
                s.SleeveLength is "Short" or "Long" ? $"{s.SleeveLength} sleeve" : null }.OfType<string>())),
            new("Manufacturer and size", string.Join(", ", new[] { Blank(s.Manufacturer), Blank(a.Size) }.OfType<string>()) is { Length: > 0 } ms ? ms : NotConfirmed),
            new("Name and number", nameNumber),
            new("Competition", Or(a.Competition, "–")),
            new("Matched game", matchedGame is null ? "Not matched"
                : matchedGame + (o.AlsoMatched is { Count: > 0 } also ? $" (also {Join(also.Select(g => g.EventName ?? g.Game).ToList())})" : "")),
            new("Match date", matchDate ?? "–"),
            // The parts, for the certificate and the shirt line under the player's name
            new("Season", Or(s.Season)),
            new("Kit", Kit(s.KitType)),
            new("Sleeve", s.SleeveLength is "Short" or "Long" ? s.SleeveLength : NotConfirmed),
            new("Manufacturer", Or(s.Manufacturer)),
            new("Size", Or(a.Size)),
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
        if (o.Manual && Blank(a.DeclaredGame) is { } claimed) notes.Add($"The game declared for your shirt is {claimed}. This has not been photo-matched.");

        var differences = a.Alterations.Select(x => $"Altered after the match: {Clean(x)}.").ToList();
        differences.AddRange(a.Inconsistencies.Select(x => $"Does not fit the claim: {Clean(x)}."));
        differences.AddRange(a.PreChecks.Where(pc => pc.Value == YesNoCantTell.No).OrderBy(pc => pc.Key)
            .Select(pc => $"Pre-check not met: {GradeEngine.PreCheckText(pc.Key)}."));

        var (gradeLabel, gradeName) = sigOnly
            ? (o.SignaturePassed == true ? ("AUTHENTIC", "Signature") : (null, null))
            : o.Grade is { } gg ? (Grades.Label(gg), o.Manual ? Grades.ManualName : Grades.Name(gg)) : ((string?)null, (string?)null);
        return new GradingReport(
            gradeLabel,
            gradeName,
            o.Passed,
            summary,
            GradeWording.Summary(o, a, s.PlayerName ?? s.NameOnBack, s.Season),
            GradeWording.SignatureLine(signature, Clean(a.SignatureAuthenticator)),
            KeyEvidence(i, evidence).Take(MaxKeyEvidence).ToList(),
            kind,
            EvidenceIntro(kind, o.Passed, shown.Count, s.ReportPhotosAsLinks, o.Manual),
            shown,
            notes,
            differences,
            o.Manual ? ManualHowItWorks : HowItWorks,
            i.ImagesAnalysed,
            // Photos listed as links aren't reproduced, so there is nothing to license.
            s.ReportPhotosAsLinks ? 0 : shown.Count,
            ReportService.Full,
            Headline(GradeText(o, a), sigOnly ? SignatureResult.NoSignature : signature),
            GradeWording.SignatureLabel(signature),
            s.ReportPhotosAsLinks,
            GradeWording.GradeSummary(o, a),
            sigOnly,
            [.. a.Inspection],
            i.ShirtImageId,
            o.Manual,
            o.Manual ? [.. a.ManualEvidence] : null,
            o.Manual && ManualReasonText.IsLong(a.ManualReason) ? ManualReasonText.Paragraphs(a.ManualReason) : null);
    }

    /// <summary>
    /// "10★ Iconic · Signature: Authentic": the signature beside the grade, never part of it. Only a signature that
    /// passed is shown: a failed or unchecked signature gets no badge.
    /// </summary>
    public static string Headline(string left, SignatureResult signature) =>
        SignatureCheck.Passes(signature) ? $"{left} · Signature: {GradeWording.SignatureLabel(signature)}" : left;

    /// <summary>The grade as the Result table writes it: "10★ Iconic", "Authentic · Shirt", "Authentic · Signature", "Failed".</summary>
    public static string GradeText(GradeOutcome o, GradingAnswers a) =>
        a.Service == ReportService.SignatureOnly
            ? o.SignaturePassed switch { true => "Authentic · Signature", false => "Failed: no grade", _ => NotConfirmed }
            : o.Failed ? "Failed: no grade"
            : o.Grade is { } g ? (o.Manual ? Grades.ManualFull(g) : Grades.Full(g)) : NotConfirmed;

    /// <summary>The Autograph row: "Not signed", "Signed, Authentic", "Signed, not checked".</summary>
    private static string Autograph(GradingAnswers a, SignatureResult signature) => signature switch
    {
        SignatureResult.NoSignature => a.Signed is null ? NotConfirmed : "Not signed",
        SignatureResult.NotChecked => "Signed, not checked",
        _ when SignatureCheck.Passes(signature) => a.Service == ReportService.SignatureOnly ? "Authentic" : "Signed, Authentic",
        _ => "Signed, did not pass",
    };

    /// <summary>The Provenance row: where the shirt came from, and whether it is documented.</summary>
    private static string ProvenanceText(GradingAnswers a)
    {
        var docs = a.ProvenanceDocuments;
        if (docs.Count == 0) return "Supplied by owner";
        if (docs.Contains(ProvenanceDocument.ClubOrKitStaffRecord))
            return a.ProvenanceLinksGame ? "Club source, with game documents" : "Club source, documented";
        if (docs.Contains(ProvenanceDocument.AuctionRecordWithHistory)) return "Auction record, documented";
        return a.ProvenanceLinksGame ? "Private collection, with game documents" : "Private collection, documented";
    }

    /// <summary>The Hologram label row: the reference the label carries and where it is on the shirt.</summary>
    private static string Hologram(string? reference, string? location)
    {
        var where = Blank(location);
        if (string.IsNullOrWhiteSpace(reference)) return where is null ? "Fixed when issued" : $"Fixed when issued, {where}";
        return where is null ? reference.Trim() : $"{reference.Trim()}, {where}";
    }

    private static string? Blank(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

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
            new("Autograph", Autograph(a, signature)),
            new("Player", Or(s.PlayerName ?? s.NameOnBack)),
            new("Club", Or(s.Club)),
            new("Season and kit", string.Join(" ", new[] { Blank(s.Season), Kit(s.KitType) is var k && k != NotConfirmed ? k : null }.OfType<string>()) is { Length: > 0 } sk ? sk : NotConfirmed),
            new("Manufacturer and size", string.Join(", ", new[] { Blank(s.Manufacturer), Blank(a.Size) }.OfType<string>()) is { Length: > 0 } ms ? ms : NotConfirmed),
            new("Name and number", Or(string.Join(" ", new[] { s.NameOnBack, s.SquadNumber }.Where(x => !string.IsNullOrWhiteSpace(x))))),
            new("Season", Or(s.Season)),
            new("Kit", Kit(s.KitType)),
            new("Sleeve", s.SleeveLength is "Short" or "Long" ? s.SleeveLength : NotConfirmed),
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
        foreach (var f in c.Findings.Where(f => f.SameMarkAs is null))
        {
            if (f.ShirtFeatureId is not { } fid || !i.Features.TryGetValue(fid, out var feature)) continue;
            var area = FeatureAreas.Of(feature);
            var answer = FeatureAreas.AnswerOf(f);
            // Every confirmed detail is shown (details are confirmed by default; the examiner can untick one).
            var confirmed = FeatureAreas.IsConfirmed(f, area);
            if (matches && answer == FeatureAnswer.Match && (confirmed || FeatureAreas.IsUnique(area, i.Shirt.PatternVaries, i.Answers.Washed)))
                list.Add(new EvidenceMark(fid, area, true, GradeWording.Caption(area, true, location: Location(feature)), Boxes.Parse(f.MatchBox), Boxes.Parse(feature.RefBox), confirmed,
                    Detail: Seen(f)));
            else if (!matches && answer == FeatureAnswer.NoMatch && (confirmed || (area is not FeatureArea.NotCompared && !FeatureAreas.IsMud(area))))
                list.Add(new EvidenceMark(fid, area, false, GradeWording.Caption(area, false, Reason(FindingWording.Of(f)), Location(feature)), Boxes.Parse(f.MatchBox), Boxes.Parse(feature.RefBox), confirmed,
                    Detail: Seen(f)));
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
    private static string EvidenceIntro(EvidenceKind kind, bool? passed, int photos, bool links, bool manual)
    {
        if (photos == 0)
            return passed == false ? "No match photos are shown. The details that don't fit are listed in the notes."
                : manual ? "Your shirt was graded by hand. It was not compared with match photos."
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

        if (a.Service == ReportService.SignatureOnly)
        {
            var who = Clean(a.SignatureAuthenticator) is { Length: > 0 } name ? name : "our signature authenticator";
            yield return a.SignatureResult switch
            {
                SignatureResult.AuthenticPhotoMatched => $"Signature photo-matched to the player signing this shirt, checked by {who}.",
                SignatureResult.Authentic => $"Signature compared with verified examples from the same period by {who}: no concerns found.",
                _ => $"The signature was checked by {who} and did not pass.",
            };
            yield return "This was a signature-only check: the shirt itself wasn't graded.";
            yield break;
        }

        if (o.Passed == false)
        {
            foreach (var pc in a.PreChecks.Where(p => p.Value == YesNoCantTell.No).OrderBy(p => p.Key))
                yield return $"Not met: {GradeEngine.PreCheckText(pc.Key)}.";
            foreach (var x in a.Inconsistencies) yield return $"Does not fit the claim: {Clean(x)}.";
            var contradicted = evidence.SelectMany(e => e.Marks).Where(m => !m.Matches).Select(m => FeatureAreas.Label(m.Area).ToLowerInvariant()).Distinct().ToList();
            if (contradicted.Count > 0)
                yield return $"Match photos from {evidence[0].Game} do not match your shirt: {Join(contradicted)}.";
            if (a.Genuine == YesNoCantTell.No) yield return "Your shirt does not appear to be genuine.";
            if (a.IsManualFail && !string.IsNullOrWhiteSpace(a.ManualReason)) yield return ManualReasonText.PageOne(a.ManualReason);
            yield break;
        }

        if (o.Manual)
        {
            if (!string.IsNullOrWhiteSpace(a.ManualReason)) yield return ManualReasonText.PageOne(a.ManualReason);
            yield return "Graded by hand: the shirt hasn't been photo-matched to a game.";
            yield break;
        }

        if (o.MatchedGame is { } game)
        {
            var date = game.EventDate is { } d ? $", {d:d MMMM yyyy}" : "";
            yield return $"Found in {game.PhotosCombined} match photo{(game.PhotosCombined == 1 ? "" : "s")} from {game.EventName ?? game.Game}{date}{(game.OtherShirtComparisonIds is { Count: > 0 } o2 ? $". {o2.Count} other photo{(o2.Count == 1 ? " from the game looks" : "s from the game look")} like a different shirt and {(o2.Count == 1 ? "was" : "were")} left out." : ", with nothing contradicting it.")}";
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
        if (SignatureCheck.Passes(SignatureCheck.Of(a))) yield return "The signature was checked separately and graded Authentic.";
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

    /// <summary>What was seen: the examiner's own wording in full, or the first sentence of the standard text.</summary>
    internal static string? Seen(FeatureFinding f) =>
        FindingWording.OwnWords(f) is not { } own ? Detail(FindingWording.Of(f))
            : Clean(own) is { Length: > 0 } t ? char.ToUpperInvariant(t[0]) + t[1..] : null;

    /// <summary>
    /// What was seen, as a line under a feature's name: the observation's first sentence, in full and never shortened.
    /// </summary>
    public static string? Detail(string? observation)
    {
        var t = Clean(observation);
        var end = t.IndexOfAny(['.', ';']);
        if (end > 0) t = t[..end];
        t = t.Trim(' ', ',');
        if (t.Length == 0) return null;
        return char.ToUpperInvariant(t[0]) + t[1..];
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
        // "Target" alone can be a bullseye-like shape in the pattern, so it only becomes "your shirt" where it means the shirt.
        t = PlainEnglish.YourShirt(t);
        t = Regex.Replace(t, @"\b(the\s+)?(target\s+shirt|reference(\s+shirt)?)\b", "your shirt", RegexOptions.IgnoreCase);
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
        if (Regex.IsMatch(text, @"\b(target\s+shirt|the target['’]s|reference)\b", RegexOptions.IgnoreCase)) problems.Add("says target shirt or reference");
        if (Regex.IsMatch(text, @"\b(I|my|I'm|I've)\b")) problems.Add("uses the first person");
        if (Regex.IsMatch(text, @"%|\bpercent\b|/\s*100|out of 100", RegexOptions.IgnoreCase)) problems.Add("gives a percentage or score");
        return problems;
    }
}
