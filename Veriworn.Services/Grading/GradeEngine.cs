using Veriworn.Core.Enum;
using Veriworn.Services.Matching;

namespace Veriworn.Services.Grading;

/// <summary>
/// Sets a shirt's grade from the examiner's fixed answers and the photo-match results (grading scale v2). The
/// photo-match results come from the examiner's decisions on the results page: the AI only suggests, and every decision
/// changes the grade straight away. Work down the table from 10★ and give the first grade whose conditions are all met.
/// Borderline answers ("Can't tell") never satisfy a condition, so the lower grade is given.
///
///   Fail  Genuine = No (reproduction, fake, or altered to mislead), any detail that doesn't fit the claimed season,
///         game or player, or the declared game's photos contradicting the shirt (2 or more that don't fit, and no
///         photo matching in any game). A failed shirt gets no grade, no report and no certificate.
///   10★   Iconic: photo-matched in 3 or more match images from one game, unwashed, no alterations.
///   10    Proven: photo-matched in 1 or 2 match images from one game, unwashed, no alterations.
///   9     Matched: photo-matched, but washed since (or altered after the match).
///   8     Issued: no photo match; made for the player or a named game (confirmed player issue, or documents linking it
///         to a game). Not proven worn.
///   A     Authentic: a genuine shirt, with no player or match link proven.
///
/// Graded by hand (<see cref="GradingAnswers.Manual"/>): no photos are looked at and the examiner gives any grade on the
/// scale, with a reason. The questions must still be answered, and a shirt that isn't genuine or doesn't fit still fails.
///
/// The signature is graded separately: as an add-on its result is shown beside the shirt grade and never changes it; a
/// signature-only check grades the signature alone (AUTHENTIC when it passes) and leaves the shirt ungraded.
///
/// Human review is flagged for: any pre-check No; a matched game the photos don't name; provenance that
/// doesn't fit the evidence; a fail. A human signs off every report whatever this says.
/// </summary>
public static class GradeEngine
{
    /// <summary>
    /// Whether the seven pre-checks must all be answered before a shirt is graded. Off for now: a person does the
    /// pre-checks at human review, outside the questionnaire. Any pre-check that is answered still counts (a No still
    /// goes to human review and caps the grade).
    /// </summary>
    public const bool PreChecksRequired = false;

    /// <summary>Whether the customer's declared game is this game: the same words, ignoring capitals and extra spaces
    /// (the declared game can be picked from the results or typed in).</summary>
    public static bool SameGame(string? declared, string? game) =>
        !string.IsNullOrWhiteSpace(declared) && !string.IsNullOrWhiteSpace(game) &&
        string.Equals(string.Join(' ', declared.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
                      string.Join(' ', game.Split(' ', StringSplitOptions.RemoveEmptyEntries)), StringComparison.OrdinalIgnoreCase);

    public static GradeOutcome Evaluate(GradingAnswers a, IReadOnlyList<GameScore> games)
    {
        // The size on the label and whether the shirt is signed are required for both services ("Unknown" is a size).
        var sizeMissing = string.IsNullOrWhiteSpace(a.Size);
        if (a.Service == ReportService.QuickOpinion)
        {
            var quickMissing = new List<string>();
            if (a.QuickOpinion is null) quickMissing.Add("Quick opinion");
            if (sizeMissing) quickMissing.Add("Size on the label");
            if (a.Signed is null) quickMissing.Add("Signed or not signed");
            return new GradeOutcome(null, PhotoMatchResult.No, null, quickMissing, [], [],
                ["Quick opinion: a written opinion only, so no grade is given."], []);
        }

        if (a.Service == ReportService.SignatureOnly)
        {
            var sigMissing = new List<string>();
            if (sizeMissing) sigMissing.Add("Size on the label");
            sigMissing.AddRange(SignatureCheck.Missing(a));
            var result = SignatureCheck.Of(a);
            bool? sigPassed = sigMissing.Count > 0 || !SignatureCheck.IsDecision(result) ? null : SignatureCheck.Passes(result);
            var sigReview = sigPassed == false ? new List<string> { "The signature failed: no signature grade, report or certificate is given." } : [];
            return new GradeOutcome(null, PhotoMatchResult.No, null, sigMissing, sigReview, [],
                [sigPassed switch
                {
                    true => "Signature-only check: the signature passed, so it is graded AUTHENTIC. The shirt itself isn't graded.",
                    false => "Signature-only check: the signature didn't pass, so it gets no grade.",
                    _ => "Signature-only check: waiting for the signature authenticator's result.",
                }], [], Failed: sigPassed == false, SignaturePassed: sigPassed);
        }

        // Graded by hand: any photo results there are don't count.
        var manual = a.IsManual;
        if (manual) games = [];

        // Every question below must be answered before a grade is given, in the order the questionnaire asks them.
        var missing = new List<string>();
        if (sizeMissing) missing.Add("Size on the label");
        if (a.GameKnown is null) missing.Add("Whether the game is known");
        else if (a.GameKnown == true && string.IsNullOrWhiteSpace(a.DeclaredGame)) missing.Add("The game the customer declared");
        if (string.IsNullOrWhiteSpace(a.Competition)) missing.Add("Competition");
        if (PreChecksRequired)
            foreach (var check in Enum.GetValues<PreCheck>())
                if (!a.PreChecks.ContainsKey(check)) missing.Add($"Pre-check: {PreCheckText(check)}");
        if (a.Washed is null) missing.Add("Washed or unwashed");
        if (a.Wear is null) missing.Add("Wear seen on the shirt");
        if (a.Genuine is null) missing.Add("Genuine shirt with correct details");
        if (a.PlayerSpec is null) missing.Add("Player spec confirmed");
        if (a.ProvenanceDocuments.Count == 0 && !a.NoProvenanceDocuments) missing.Add("Provenance documents supplied");
        if (a.ProvenanceFitsEvidence is null) missing.Add("Provenance fits the evidence");
        if (a.Signed is null) missing.Add("Signed or not signed");

        var review = new List<string>();
        var steps = new List<string>();
        var caps = new List<string>();

        var preCheckNo = a.PreChecks.Where(p => p.Value == YesNoCantTell.No).Select(p => p.Key).OrderBy(p => p).ToList();
        foreach (var p in preCheckNo) review.Add($"Pre-check answered No: {PreCheckText(p)}.");
        if (a.ProvenanceFitsEvidence == YesNoCantTell.No) review.Add("The customer's provenance doesn't fit the evidence.");

        // A shirt can be worn in more than one game, so it can be photo-matched to each of them. The grade is set by one:
        // the declared game if it is one of them, otherwise the strongest (highest level, then most photos, then most
        // unique features matching). The others are matched too, and listed with it.
        var qualifying = games.Where(g => g.Level is GameMatchLevel.Full or GameMatchLevel.SinglePhoto)
            .OrderByDescending(g => SameGame(a.DeclaredGame, g.Game) || SameGame(a.DeclaredGame, g.EventName))
            .ThenByDescending(g => g.Level).ThenByDescending(g => g.PhotosCombined).ThenByDescending(g => g.DistinctiveAgreements)
            .ToList();
        var matched = qualifying.FirstOrDefault();
        if (qualifying.Count > 1)
            steps.Add($"Also photo-matched: {string.Join("; ", qualifying.Skip(1).Select(g => g.Game))}. The grade is set by {matched!.Game}.");
        // The photos' details name the game. Failing that, the examiner confirms it by declaring this game in the
        // questionnaire. The match date is never needed.
        var examinerConfirmed = matched is not null && SameGame(a.DeclaredGame, matched.Game);
        if (matched is { Confirmed: false } && !examinerConfirmed)
            review.Add($"The match photos don't name their game ({matched.Game}). Declare this game in the questionnaire to confirm it.");
        if (matched is { Confirmed: false } && examinerConfirmed)
            steps.Add($"Game confirmed by the examiner: {matched.Game}.");

        var photoMatch = matched?.Level switch
        {
            GameMatchLevel.Full => PhotoMatchResult.ThreePhotos,
            GameMatchLevel.SinglePhoto => PhotoMatchResult.SinglePhoto,
            _ => PhotoMatchResult.No,
        };

        var declared = string.IsNullOrWhiteSpace(a.DeclaredGame) ? null : games.FirstOrDefault(g => SameGame(g.Game, a.DeclaredGame));
        // A player can wear more than one shirt in a game: with a confirmed photo, the ones that don't fit are another shirt's.
        if (matched is { OtherShirtComparisonIds: { Count: > 0 } others })
            steps.Add($"{others.Count} photo{(others.Count == 1 ? " looks" : "s look")} like a different shirt worn in {matched.Game}, and {(others.Count == 1 ? "was" : "were")} left out.");
        // The examiner decides every photo. In a game with no confirmed photo, one the AI reads as contradicting the shirt
        // can't be ignored: it waits for a human.
        // Once any game is photo-matched, photos that don't fit change nothing.
        if (matched is null && declared is { AiContradictionsAwaiting: > 0 })
            review.Add($"{declared.AiContradictionsAwaiting} photo(s) from {declared.Game} that the AI reads as contradicting the shirt are waiting for your decision (Match or Not a match).");
        // One matching photo is enough, whichever game it is from and even while it waits to be confirmed: only a shirt
        // with none can fail on its photos.
        var waiting = matched is null ? games.Where(g => g.AiSuggestedMatches > 0).ToList() : [];
        if (declared is { ContradictingComparisonIds.Count: > 0 })
            foreach (var g in waiting)
                review.Add($"{g.AiSuggestedMatches} photo(s) from {g.Game} look like a match and are waiting for you to confirm them.");
        var declaredContradicted = matched is null && waiting.Count == 0 && declared?.Level == GameMatchLevel.Contradicted;
        if (matched is not null && declared?.Level == GameMatchLevel.Contradicted)
            review.Add($"The photos from the declared game ({declared.Game}) don't fit the shirt, but it is photo-matched to {matched.Game}. Check which game the customer means.");
        var doesNotFit = preCheckNo.Select(FitsWhat).Concat(a.Inconsistencies.Count > 0 ? ["season"] : [])
            .Concat(declaredContradicted ? ["game"] : []).Distinct().ToList();
        var inconsistencies = preCheckNo.Count + a.Inconsistencies.Count;

        // Caps, for the report's "what limits your grade".
        var alterations = a.Alterations.Count > 0;
        var documented = a.ProvenanceDocuments.Count > 0;
        if (alterations) caps.Add("Alterations after the match: highest possible grade is 9.");
        if (a.Washed == true) caps.Add("Washed: highest possible grade is 9.");
        if (photoMatch != PhotoMatchResult.ThreePhotos) caps.Add("Fewer than 3 match images: highest possible grade is 10.");
        if (photoMatch == PhotoMatchResult.No) caps.Add("No photo match: highest possible grade is 8.");
        if (photoMatch == PhotoMatchResult.No && a.PlayerSpec != YesNoCantTell.Yes && !(documented && a.ProvenanceLinksGame))
            caps.Add("Not linked to the player or a named game: highest possible grade is Authentic.");
        if (inconsistencies > 0 || declaredContradicted || a.Genuine == YesNoCantTell.No) caps.Add("Details don't fit the claim, or the shirt isn't genuine: it fails, with no grade.");

        // The examiner's own grade isn't limited by the rules above.
        if (manual) caps.Clear();

        Grade? grade = null;
        var failed = false;
        void Give(Grade g, string why) { grade = g; steps.Add(why); }
        void Fail(string why) { failed = true; steps.Add(why); }

        if (missing.Count > 0)
            steps.Add("Not graded: answers are missing.");
        else if (a.Genuine == YesNoCantTell.No)
            Fail("Failed: not genuine (reproduction, fake, or details altered to mislead). No grade is given.");
        else if (declaredContradicted)
            Fail($"Failed: the match photos from the declared game ({declared!.Game}) contradict the shirt. No grade is given.");
        else if (inconsistencies > 0)
            Fail($"Failed: {inconsistencies} detail{(inconsistencies == 1 ? " doesn't" : "s don't")} fit the claimed season, game or player. No grade is given.");
        else if (a.IsManualFail && !string.IsNullOrWhiteSpace(a.ManualReason))
            Fail("Failed by the examiner, for the reason given. No grade is given.");
        else if (manual && !a.ManualFailed && a.ManualGrade is { } given && !string.IsNullOrWhiteSpace(a.ManualReason))
            Give(given, $"{Grades.ManualFull(given)}, with no photo match, for the reason the examiner gave.");
        else if (manual)
            steps.Add("Not graded: choose the grade, or Fail, and say what it is based on.");
        else if (matched is not null && !alterations && a.Washed == false && photoMatch == PhotoMatchResult.ThreePhotos)
            Give(Grade.Iconic, $"Grade 10★ Iconic: photo-matched in {matched.PhotosCombined} match images, unwashed, no alterations.");
        else if (matched is not null && !alterations && a.Washed == false)
            Give(Grade.Proven, $"Grade 10 Proven: photo-matched in {matched.PhotosCombined} match image{(matched.PhotosCombined == 1 ? "" : "s")} (3 are needed for 10★), unwashed.");
        else if (matched is not null)
            Give(Grade.Matched, alterations
                ? "Grade 9 Matched: photo-matched, but alterations after the match rule out 10★ and 10."
                : "Grade 9 Matched: photo-matched, but the shirt has since been washed.");
        else if (a.PlayerSpec == YesNoCantTell.Yes || (documented && a.ProvenanceLinksGame))
            Give(Grade.Issued, a.PlayerSpec == YesNoCantTell.Yes
                ? "Grade 8 Issued: made for the player (confirmed player issue), not proven worn: no photo match."
                : "Grade 8 Issued: documents link it to a named game, not proven worn: no photo match.");
        else if (a.Genuine == YesNoCantTell.Yes)
            Give(Grade.Authentic, "Grade Authentic: a genuine shirt, with no player or match link proven.");
        else
        {
            steps.Add("Not graded: genuineness couldn't be decided, which the rules don't cover.");
            review.Add("Genuineness couldn't be decided (answered Can't tell).");
        }

        if (failed) review.Add("The shirt is about to fail authentication: no grade, report or certificate is given.");

        return new GradeOutcome(grade, photoMatch, matched, missing, review, caps, steps, doesNotFit, [.. qualifying.Skip(1)], failed, Manual: manual);
    }

    /// <summary>Which part of the customer's claim a failed pre-check is about, for the fail sentence.</summary>
    private static string FitsWhat(PreCheck p) => p switch
    {
        PreCheck.NameAndNumber => "player",
        PreCheck.SleeveLength => "game",
        _ => "season",
    };

    public static string PreCheckText(PreCheck p) => p switch
    {
        PreCheck.ClubOrCountry => "Shirt matches the declared club or country",
        PreCheck.SeasonAndKit => "Shirt matches the declared season and kit (home, away, third, goalkeeper)",
        PreCheck.ManufacturerAndDesign => "Manufacturer and design are correct for that season",
        PreCheck.SleeveLength => "Sleeve length matches the declared game photos",
        PreCheck.NameAndNumber => "Name and number match the declared player (spelling checked against the shirt itself)",
        PreCheck.CompetitionPatches => "Competition patches are correct for the declared competition and date",
        _ => "Any one-off prints are correct for the date (e.g. commemorative patches, charity logos, special messages)",
    };
}
