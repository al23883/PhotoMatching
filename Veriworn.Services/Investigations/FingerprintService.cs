using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Imaging;
using Veriworn.Services.Matching;
using Veriworn.Services.Vision;
using Veriworn.Services.Interfaces;

namespace Veriworn.Services.Investigations;

/// <summary>Stage 1: studies the reference photos of the physical shirt and records its identifying features.</summary>
public class FingerprintService(
    VeriwornDbContext db, IClaudeKeys keys, IOptions<ClaudeOptions> options, ILogger<FingerprintService> log) : IFingerprintService
{
    /// <param name="model">The main model chosen for the run that needs the fingerprint; null = the configured default.</param>
    public async Task<(long In, long Out)> BuildAsync(int shirtId, CancellationToken ct, string? model = null)
    {
        var shirt = await db.Shirts.Include(s => s.Images).Include(s => s.Features)
            .FirstOrDefaultAsync(s => s.Id == shirtId, ct) ?? throw new KeyNotFoundException($"Shirt {shirtId} not found.");
        if (shirt.Images.Count == 0)
            throw new InvalidOperationException("Upload at least one reference photo (ideally front, back and both sides) first.");
        using var trace = AiTraceScope.Begin(new(CompanyId: shirt.CompanyId, ShirtId: shirt.Id));
        // The shirt's company pays for its AI requests, with its own key.
        var vision = (await keys.VisionForCompanyAsync(shirt.CompanyId, ct)).WithModel(model);

        shirt.FingerprintStatus = FingerprintStatus.Building;
        shirt.FingerprintError = null;
        await db.SaveChangesAsync(ct);

        try
        {
            var parts = new List<VisionPart> { VisionPart.FromText(DescribeShirt(shirt)) };
            var ordered = shirt.Images.OrderBy(i => i.View).ThenBy(i => i.Id).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                var img = ordered[i];
                parts.Add(VisionPart.FromText($"Reference photo {i + 1} {ViewMap.Label($"ref{i + 1}")} (zoom name \"ref{i + 1}\"): {ShirtViews.Describe(img.View)}{(string.IsNullOrWhiteSpace(img.Notes) ? "" : $" ({img.Notes})")}"));
                parts.Add(VisionPart.FromImage(img.FileId));
            }
            var userFeatures = shirt.Features.Where(f => f.CreatedByUser && !f.Archived).ToList();
            if (userFeatures.Count > 0)
                parts.Add(VisionPart.FromText("Features already recorded by a human examiner (do not repeat them):\n" +
                    string.Join("\n", userFeatures.Select(f => $"- {f.Category} at {f.Region}: {f.Description}"))));

            var zoomable = ordered.Select((img, i) => (Name: $"ref{i + 1}", img.FileId)).ToDictionary(x => x.Name, x => x.FileId);
            var result = await vision.RequestAsync<FingerprintResult>(
                "fingerprint", Prompts.Fingerprint, parts, Schemas.Fingerprint, options.Value.FingerprintEffort,
                zoomable, options.Value.FingerprintMaxZooms, ct);
            long tokensIn = result.InputTokens, tokensOut = result.OutputTokens;

            // An answer whose boxes look like pixels loses every box (see below), which leaves the evidence with no
            // rings on the reference photos at all. That is an occasional slip, not the norm, so ask once more.
            if (Boxes.LooksLikePixels(result.Value.Features.Select(x => (IReadOnlyList<int>?)x.Box)))
            {
                log.LogWarning("Fingerprint for shirt {ShirtId}: boxes out of range ({Boxes}), retrying once", shirtId,
                    string.Join("; ", result.Value.Features.Where(x => x.Box is { Count: 4 } && !Boxes.InRange(x.Box))
                        .Select(x => $"photo {x.ReferencePhoto} [{string.Join(",", x.Box)}]")));
                result = await vision.RequestAsync<FingerprintResult>(
                    "fingerprint", Prompts.Fingerprint, parts, Schemas.Fingerprint, options.Value.FingerprintEffort,
                    zoomable, options.Value.FingerprintMaxZooms, ct);
                tokensIn += result.InputTokens; tokensOut += result.OutputTokens;
            }
            var fp = result.Value;

            // Replace model-generated features; keep anything a person added or verified. Old features that earlier
            // reports still refer to are archived rather than deleted, so those reports keep their detail.
            var replaced = shirt.Features.Where(f => !f.CreatedByUser && !f.UserVerified && !f.Archived).ToList();
            var replacedIds = replaced.Select(f => f.Id).ToList();
            var stillReferenced = (await db.FeatureFindings
                .Where(ff => ff.ShirtFeatureId != null && replacedIds.Contains(ff.ShirtFeatureId.Value))
                .Select(ff => ff.ShirtFeatureId!.Value).Distinct().ToListAsync(ct)).ToHashSet();
            foreach (var old in replaced)
            {
                if (stillReferenced.Contains(old.Id)) old.Archived = true;
                else db.ShirtFeatures.Remove(old);
            }

            // If any box is out of range the model answered in pixels; keep the features but drop every box.
            // Each box is given in the picture the feature was seen in (a reference photo or a zoom into one) and
            // mapped onto that whole reference photo here.
            var useBoxes = !Boxes.LooksLikePixels(fp.Features.Select(x => (IReadOnlyList<int>?)x.Box));
            var views = new ViewMap();
            for (var i = 0; i < ordered.Count; i++) views.Add($"ref{i + 1}", $"ref{i + 1}");
            views.AddZooms(result.ZoomViews);
            foreach (var f in fp.Features)
            {
                var placed = useBoxes ? PlaceOnReference(f, views, ordered.Count) : null;
                var refImage = placed is { } pl ? ordered[pl.Photo - 1] : null;
                var box = placed?.Box;
                shirt.Features.Add(new ShirtFeature
                {
                    Category = Enum.TryParse<FeatureCategory>(f.Category, out var c) ? c : FeatureCategory.Other,
                    Area = Enum.TryParse<FeatureArea>(f.Area, out var area) ? area : null,
                    Permanence = Enum.TryParse<Permanence>(f.Permanence, out var p) ? p : Permanence.SemiPermanent,
                    Region = Truncate(f.Region, 300),
                    Description = f.Description,
                    Distinctiveness = Math.Clamp(f.Distinctiveness, 1, 5),
                    BestViews = string.Join(",", f.BestViews.Distinct()),
                    RefImageId = box is null ? null : refImage!.Id,
                    RefBox = box,
                });
            }

            // Fill in any kit details the user left blank.
            shirt.Club ??= Blank(fp.Kit.Club);
            shirt.Season ??= Blank(fp.Kit.Season);
            shirt.KitType ??= Blank(fp.Kit.KitType);
            shirt.Manufacturer ??= Blank(fp.Kit.Manufacturer);
            shirt.SquadNumber ??= Blank(fp.Kit.SquadNumber);
            shirt.NameOnBack ??= Blank(fp.Kit.NameOnBack);
            shirt.SleeveLength ??= Sleeves.ShirtSleeve(fp.Kit.SleeveLength);

            // What the photos actually show. Searching uses this, so a wrongly typed season or kit can't hide matches.
            var k = fp.Kit;
            shirt.ObservedKit = Truncate(string.Join(", ", new[]
            {
                string.Join(" ", new[] { Blank(k.Club), Blank(k.Season), Blank(k.KitType) }.Where(x => x is not null)),
                Blank(k.Manufacturer) is { } m ? $"made by {m}" : null,
                Blank(k.SquadNumber) is { } n ? $"number {n}" : null,
                Blank(k.NameOnBack) is { } nb ? $"name {nb}" : null,
            }.Where(x => !string.IsNullOrWhiteSpace(x))), 300);

            // Where the logo, crest and sponsor are on the best front photo: comparisons zoom on these areas.
            var lm = fp.FrontLandmarks;
            var lmImage = lm is not null && lm.ReferencePhoto >= 1 && lm.ReferencePhoto <= ordered.Count ? ordered[lm.ReferencePhoto - 1] : null;
            shirt.LandmarksJson = lmImage is null ? null : LandmarkSet.From(lmImage.Id, lm!.ManufacturerLogo, lm.Crest, lm.Sponsor)?.ToJson();

            shirt.FingerprintSummary = fp.Summary +
                (string.IsNullOrWhiteSpace(fp.PhotographyGaps) ? "" : "\n\nTo improve matching: " + fp.PhotographyGaps);
            shirt.FingerprintStatus = FingerprintStatus.Ready;
            shirt.FingerprintUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);
            return (tokensIn, tokensOut);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogError(ex, "Fingerprint failed for shirt {ShirtId}", shirtId);
            shirt.FingerprintStatus = FingerprintStatus.Failed;
            shirt.FingerprintError = ex.Message;
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    public static string DescribeShirt(Shirt s)
    {
        var bits = new List<string>();
        void Add(string label, string? v) { if (!string.IsNullOrWhiteSpace(v)) bits.Add($"{label}: {v}"); }
        Add(s.IsCountry ? "National team" : "Club", s.Club); Add("Season", s.Season); Add("Kit", s.KitType); Add("Manufacturer", s.Manufacturer);
        Add("Player", s.PlayerName); Add("Squad number", s.SquadNumber); Add("Name on back", s.NameOnBack);
        var typed = bits.Count == 0 ? "Target shirt: no details typed." : "Target shirt (details typed by the user). " + string.Join("; ", bits);
        // The examiner's own "Info for AI prompt", on its own so it isn't read as one more typed detail.
        if (!string.IsNullOrWhiteSpace(s.Notes))
            typed += "\nInformation from the examiner about this shirt (take it into account; like the typed details, the photos win if they plainly disagree):\n" + s.Notes.Trim();
        if (Sleeves.ShirtSleeve(s.SleeveLength) is { } sleeve)
            typed += $"\nSleeves: the target shirt is {Sleeves.Describe(sleeve)}. Any player whose shirt is plainly {(sleeve == Sleeves.Short ? "long-sleeved" : "short-sleeved (with or without a base layer)")} is wearing a different shirt.";
        if (!string.IsNullOrWhiteSpace(s.ObservedKit))
            typed += $"\nKit as identified from the reference photos: {s.ObservedKit}. " +
                     "If the typed details disagree with the reference photos, trust the photos.";
        var emphasis = MatchTargets.GuidanceFor(s.MatchOn).ToList();
        if (emphasis.Count > 0)
            typed += "\nThe examiner has asked you to pay particular attention to " + string.Join("; ", emphasis) +
                     ". Look especially hard at these and make sure they are well covered, but still record every other identifying feature you find.";
        return typed;
    }

    private static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) || s.Equals("unknown", StringComparison.OrdinalIgnoreCase) ? null : s.Trim();
    private static string Truncate(string s, int n) => s.Length <= n ? s : s[..n];

    /// <summary>
    /// Which reference photo (1-based) a feature's box is on, and the box on the whole of it. The box is given in the
    /// picture boxIn names ("ref2", or a zoom such as "zoom-3", which belongs to the photo it was cut from); with no
    /// boxIn, or an unknown one, it is a whole-photo box on referencePhoto. Null when there is no usable box.
    /// </summary>
    internal static (int Photo, string Box)? PlaceOnReference(FingerprintFeature f, ViewMap views, int photoCount)
    {
        if (views.Resolve(f.BoxIn, f.Box, $"ref{f.ReferencePhoto}") is not { } r) return null;
        if (!r.Image.StartsWith("ref", StringComparison.Ordinal) || !int.TryParse(r.Image[3..], out var n) || n < 1 || n > photoCount) return null;
        return Boxes.Format(r.Box) is { } box ? (n, box) : null;
    }
}
