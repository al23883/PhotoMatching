using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Grading;
using Veriworn.Services.Helpers;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Reports;
using Veriworn.Services.Storage;

namespace Veriworn.Services;

public sealed class ShirtReportService(
    VeriwornDbContext db, GradingService grading, ImageLoader images, IFileStore files, IFileService fileService, ICurrentUser currentUser) : IShirtReportService
{
    private const string DefaultPrefix = "TM-";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<ServiceResult<ApiShirtReportResponse>> GetAsync(int shirtId)
    {
        var shirt = await grading.MyShirtAsync(shirtId);
        if (shirt is null) return ServiceError.NotFound();
        return await BuildResponseAsync(shirt, baseUrl: null);
    }

    public async Task<ServiceResult<ApiShirtReportResponse>> IssueAsync(int shirtId, ApiIssueReportRequest request)
    {
        var shirt = await grading.MyShirtAsync(shirtId);
        if (shirt is null) return ServiceError.NotFound();

        var ctx = await LoadAsync(shirt);
        var blockers = Blockers(ctx);
        if (blockers.Count > 0) return ServiceError.BadRequest(blockers[0]);
        if (HologramMissing(ctx.Answers)) return ServiceError.BadRequest("Say where the hologram goes on the shirt first.");

        var uid = currentUser.Id;
        var signature = await db.Signatures.AsNoTracking()
            .Where(s => s.OwnerId == uid && (request.SignatureId == null ? s.IsDefault : s.Id == request.SignatureId))
            .FirstOrDefaultAsync();
        if (signature is null) return ServiceError.BadRequest("Add a signature in My Profile before signing a report.");
        var user = await db.Users.AsNoTracking().FirstAsync(u => u.Id == uid);
        var signerName = Text.Clean(signature.SignerName) ?? Text.Clean(user.DisplayName);
        var signerRole = Text.Clean(signature.SignerRole);
        if (signerName is null || signerRole is null)
            return ServiceError.BadRequest("Every report needs the signer's full name and role: add them to your signature in My Profile.");

        var report = await db.ShirtReports.FirstOrDefaultAsync(r => r.ShirtId == shirtId);
        if (report is null)
        {
            // The reference comes from the row id, so the row is saved once to get it.
            report = new ShirtReport { ShirtId = shirtId, CompanyId = shirt.CompanyId, Reference = $"pending-{Guid.NewGuid():N}", Issue = 0 };
            db.ShirtReports.Add(report);
            await db.SaveChangesAsync();
            // Reports issued before the random code was added keep the reference they were printed with.
            report.Reference = ReportReference.New(await PrefixAsync(shirt.CompanyId), report.Id);
        }

        var issuedUtc = DateTime.UtcNow;
        var companyName = await BrandNameAsync(shirt.CompanyId);
        var verifyBase = await TemplateTextAsync(shirt.CompanyId, "verifyAddress", 200);
        var built = Build(ctx, report.Reference, $"{signerName}, {signerRole}", issuedUtc, VerifyUrl(request.BaseUrl, report.Reference, verifyBase), companyName,
            await HeroImageAsync(shirt.Id));
        var snapshot = JsonSerializer.Serialize(built, Json);
        var signatureResult = SignatureCheck.Of(ctx.Answers);
        var reviewNote = ctx.Outcome.NeedsReview ? Text.Clean(request.ReviewNote, 2000) : null;

        report.Issue++;
        report.Kind = ctx.Answers.Service;
        report.RunId = ctx.Answers.Service == ReportService.Full ? ctx.Run?.Id : null;
        report.SnapshotJson = snapshot;
        report.Grade = ctx.Outcome.Grade;
        report.SignatureResult = signatureResult;
        report.IssuedUtc = issuedUtc;
        report.IssuedById = uid;
        report.SignerName = signerName;
        report.SignerRole = signerRole;
        // The issued report keeps its own copy of the signature, so it never changes if the signer edits or deletes theirs.
        var signatureBytes = await files.ReadAsync(signature.FileId)
            ?? throw new InvalidOperationException("The signature image is missing.");
        var signatureFile = files.Add(signatureBytes, "signature.png", "image/png", StoredFileKind.ReportSignature,
            report.CompanyId, shirtId: report.ShirtId, ownerId: uid);
        report.ReviewNote = reviewNote;
        report.ImagesAnalysed = built.ImagesAnalysed;
        report.ImagesLicensed = built.ImagesLicensed;
        var version = new ShirtReportIssue
        {
            Issue = report.Issue, IssuedUtc = issuedUtc, Kind = report.Kind, Grade = report.Grade, SignatureResult = signatureResult,
            Headline = built.Headline ?? "", SnapshotJson = snapshot, IssuedById = uid, SignerName = signerName, SignerRole = signerRole,
            ReviewNote = reviewNote, ImagesAnalysed = built.ImagesAnalysed, ImagesLicensed = built.ImagesLicensed,
        };
        report.Issues.Add(version);
        // In the same save as the report, so there is never one without the other.
        db.ReportAuditLogs.Add(new ReportAuditLog
        {
            IssuedUtc = issuedUtc, ShirtId = shirtId, CompanyId = report.CompanyId, Reference = report.Reference, Issue = report.Issue,
            UserId = uid, UserEmail = user.Email, SignerName = signerName,
        });
        await db.SaveChangesAsync();
        // The signature on the version before stays with that version, so it can still be opened as it was signed.
        report.SignatureFileId = version.SignatureFileId = signatureFile.Id;
        await db.SaveChangesAsync();

        return await BuildResponseAsync(shirt, request.BaseUrl);
    }

    public async Task<ServiceResult<ApiShirtReportResponse>> SetOptionsAsync(int shirtId, ApiReportOptionsRequest request)
    {
        var shirt = await grading.MyShirtAsync(shirtId, tracked: true);
        if (shirt is null) return ServiceError.NotFound();

        var links = request.Links ?? [];
        var urls = new Dictionary<int, string?>();
        foreach (var l in links)
        {
            if (!WebLink.TryClean(l.Url, out var url)) return ServiceError.BadRequest(WebLink.NotAnAddress(url));
            urls[l.SourceImageId] = url;
        }
        // Only photos from the shirt company's own libraries.
        var ids = urls.Keys.ToList();
        var photos = await db.SourceImages.Where(i => ids.Contains(i.Id) && i.Library!.CompanyId == shirt.CompanyId).ToListAsync();
        if (photos.Count != ids.Count) return ServiceError.NotFound();
        foreach (var p in photos) p.Url = urls[p.Id];
        shirt.ReportPhotosAsLinks = request.PhotosAsLinks;
        await db.SaveChangesAsync();
        return await BuildResponseAsync(shirt, baseUrl: null);
    }

    public async Task<ServiceResult<ApiShirtReportResponse>> SetHologramAsync(int shirtId, ApiHologramRequest request)
    {
        var shirt = await grading.MyShirtAsync(shirtId);
        if (shirt is null) return ServiceError.NotFound();
        var saved = await db.ShirtGradings.FirstOrDefaultAsync(g => g.ShirtId == shirtId);
        if (saved is null) db.ShirtGradings.Add(saved = new ShirtGrading { ShirtId = shirtId, UpdatedUtc = DateTime.UtcNow });
        var answers = GradingService.Parse(saved.AnswersJson) with { HologramLocation = Text.Clean(request.Location, 100) };
        saved.AnswersJson = JsonSerializer.Serialize(answers, GradingService.AnswersJson);
        await db.SaveChangesAsync();
        return await BuildResponseAsync(shirt, baseUrl: null);
    }

    public async Task<ServiceResult<ApiFileResponse>> GetSignatureAsync(int shirtId)
    {
        var shirt = await grading.MyShirtAsync(shirtId);
        if (shirt is null) return ServiceError.NotFound();
        var r = await db.ShirtReports.AsNoTracking().FirstOrDefaultAsync(x => x.ShirtId == shirtId);
        return await fileService.SendAsync(r?.SignatureFileId, noCache: true);
    }

    // ---- one version, for the shirt's own company ---------------------------------------------

    public async Task<ServiceResult<ApiVerifyResponse>> GetVersionAsync(int shirtId, int version) =>
        await IssuedReferenceAsync(shirtId) is { } reference ? await VerifyAsync(reference, version) : ServiceError.NotFound();

    public async Task<ServiceResult<ApiFileResponse>> GetVersionPhotoAsync(int shirtId, int version, int n, string side, int? mark = null, string? part = null) =>
        await IssuedReferenceAsync(shirtId) is { } reference ? await VerifyPhotoAsync(reference, n, side, mark, part, version) : ServiceError.NotFound();

    public async Task<ServiceResult<ApiFileResponse>> GetVersionSignatureAsync(int shirtId, int version) =>
        await IssuedReferenceAsync(shirtId) is { } reference ? await VerifySignatureAsync(reference, version) : ServiceError.NotFound();

    /// <summary>The reference of a shirt's issued report; null when it has none or the shirt isn't the open company's.</summary>
    private async Task<string?> IssuedReferenceAsync(int shirtId) =>
        await grading.MyShirtAsync(shirtId) is null ? null
            : await db.ShirtReports.AsNoTracking().Where(r => r.ShirtId == shirtId && r.Issue > 0).Select(r => r.Reference).FirstOrDefaultAsync();

    // ---- public verification ------------------------------------------------------------------

    public async Task<ServiceResult<ApiVerifyResponse>> VerifyAsync(string reference, int? version = null)
    {
        var r = await IssuedAsync(reference, version);
        if (r is null) return ServiceError.NotFound();
        var company = await db.Companies.AsNoTracking().Where(c => c.Id == r.CompanyId)
            .Select(c => new { c.Name, HasLogo = c.LogoFileId != null, c.PrimaryColor, c.SecondaryColor, c.ReportTemplateJson,
                c.Website, c.Phone, c.Email, c.LegalName, c.CertificateTemplateJson }).FirstAsync();
        var report = JsonSerializer.Deserialize<GradingReport>(r.SnapshotJson, Json)!;
        return new ApiVerifyResponse(r.Reference, company.Name, company.HasLogo, report, r.IssuedUtc, r.Issue, await HistoryAsync(r.Id),
            company.PrimaryColor, company.SecondaryColor, company.ReportTemplateJson,
            company.Website, company.Phone, company.Email, company.LegalName, company.CertificateTemplateJson,
            r.SignatureFileId is not null);
    }

    public async Task<ServiceResult<ApiFileResponse>> VerifyPhotoAsync(string reference, int n, string side, int? mark = null, string? part = null, int? version = null)
    {
        var r = await IssuedAsync(reference, version);
        if (r is null) return ServiceError.NotFound();
        var report = JsonSerializer.Deserialize<GradingReport>(r.SnapshotJson, Json)!;
        // The shirt's main photo as shown on page 1 (n is ignored).
        if (side == "hero")
        {
            if (report.ShirtImageId is not { } heroId) return ServiceError.NotFound();
            var heroFile = await db.ShirtImages.AsNoTracking().Where(i => i.Id == heroId && i.ShirtId == r.ShirtId).Select(i => (int?)i.FileId).FirstOrDefaultAsync();
            if (heroFile is not int hf) return ServiceError.NotFound();
            PreparedImage hero;
            try { hero = images.Crop(hf, [0, 0, 1000, 1000], enhance: false, minLongEdge: 900); }
            catch (Exception ex) when (ex is StoredFileMissingException or InvalidOperationException) { return ServiceError.NotFound(); }
            return new ApiFileResponse(hero.MediaType, Content: Convert.FromBase64String(hero.Base64));
        }
        // A photo the examiner added to a shirt graded by hand: only those in the issued report.
        if (side == "manual")
        {
            if (n < 0 || report.ManualEvidence?.ElementAtOrDefault(n)?.FileId is not { } addedId) return ServiceError.NotFound();
            if (!await db.StoredFiles.AnyAsync(f => f.Id == addedId && f.ShirtId == r.ShirtId && f.Kind == StoredFileKind.ReportEvidence)) return ServiceError.NotFound();
            PreparedImage added;
            try { added = images.Crop(addedId, [0, 0, 1000, 1000], enhance: false, minLongEdge: 900); }
            catch (Exception ex) when (ex is StoredFileMissingException or InvalidOperationException) { return ServiceError.NotFound(); }
            return new ApiFileResponse(added.MediaType, Content: Convert.FromBase64String(added.Base64));
        }
        if (n < 0 || n >= report.Evidence.Count) return ServiceError.NotFound();
        var e = report.Evidence[n];
        // Only the crops shown in the issued report, of photos belonging to the report's company and shirt.
        int? fileId = null;
        int[]? box = null;
        if (side == "match")
        {
            fileId = await db.SourceImages.AsNoTracking().Where(i => i.Id == e.SourceImageId && i.Library!.CompanyId == r.CompanyId)
                .Select(i => i.FileId).FirstOrDefaultAsync();
            box = e.MatchCrop;
        }
        else if (side == "shirt" && mark is { } k)
        {
            // A feature shown on another of the customer's photos: only that mark's photo and crop, as issued.
            var m = e.Marks.FirstOrDefault(x => x.Number == k);
            if (m?.ShirtImageId is { } mid && m.ShirtCrop is { } mc)
            {
                fileId = await db.ShirtImages.AsNoTracking().Where(i => i.Id == mid && i.ShirtId == r.ShirtId)
                    .Select(i => (int?)i.FileId).FirstOrDefaultAsync();
                box = mc;
            }
        }
        else if (side == "shirt" && e.ShirtImageId is { } sid)
        {
            fileId = await db.ShirtImages.AsNoTracking().Where(i => i.Id == sid && i.ShirtId == r.ShirtId)
                .Select(i => (int?)i.FileId).FirstOrDefaultAsync();
            box = e.ShirtCrop;
        }
        if (fileId is not int file || box is null) return ServiceError.NotFound();
        // The close-up of one feature: always a piece of the crop as issued, never anything outside it.
        if (part is not null)
        {
            if (Boxes.Parse(part) is not { } piece || Boxes.PartOf(box, piece) is not { } closeUp) return ServiceError.BadRequest("The close-up must be inside the photo as issued.");
            box = closeUp;
        }
        PreparedImage img;
        try { img = images.Crop(file, box, enhance: false, minLongEdge: 900); }
        catch (Exception ex) when (ex is StoredFileMissingException or InvalidOperationException) { return ServiceError.NotFound(); }
        return new ApiFileResponse(img.MediaType, Content: Convert.FromBase64String(img.Base64));
    }

    public async Task<ServiceResult<ApiFileResponse>> VerifyLogoAsync(string reference)
    {
        var r = await IssuedAsync(reference);
        if (r is null) return ServiceError.NotFound();
        var logo = await db.Companies.AsNoTracking().Where(c => c.Id == r.CompanyId).Select(c => c.LogoFileId).FirstAsync();
        return await fileService.SendAsync(logo);
    }

    public async Task<ServiceResult<ApiFileResponse>> VerifySignatureAsync(string reference, int? version = null) =>
        await fileService.SendAsync((await IssuedAsync(reference, version))?.SignatureFileId, noCache: true);

    // ---- helpers ------------------------------------------------------------------------------

    /// <summary>
    /// An issued report by its reference (case and spaces ignored; the old ones without a code still work); null for unknown or never-issued references. With a
    /// version, the report as that version had it (never saved: the row isn't tracked); null when there is no such version.
    /// </summary>
    private async Task<ShirtReport?> IssuedAsync(string reference, int? version = null)
    {
        if (ReportReference.Normalise(reference) is not { } key) return null;
        var report = await db.ShirtReports.AsNoTracking().FirstOrDefaultAsync(r => r.Reference == key && r.Issue > 0);
        if (report is null || version is null) return report;
        var issue = await db.ShirtReportIssues.AsNoTracking().FirstOrDefaultAsync(i => i.ShirtReportId == report.Id && i.Issue == version);
        if (issue is null) return null;
        report.Issue = issue.Issue;
        report.IssuedUtc = issue.IssuedUtc;
        report.SnapshotJson = issue.SnapshotJson;
        report.SignatureFileId = issue.SignatureFileId;
        return report;
    }


    private Task<List<ApiReportIssueResponse>> HistoryAsync(int reportId) =>
        db.ShirtReportIssues.AsNoTracking().Where(i => i.ShirtReportId == reportId).OrderByDescending(i => i.Issue)
            .Select(i => new ApiReportIssueResponse(i.Issue, i.IssuedUtc, i.Kind.ToString(), i.Headline, i.SignerName, i.SignerRole))
            .ToListAsync();

    private async Task<GradingService.GradingContext> LoadAsync(Shirt shirt)
    {
        var saved = await db.ShirtGradings.AsNoTracking().FirstOrDefaultAsync(g => g.ShirtId == shirt.Id);
        return await grading.LoadAsync(shirt, saved, GradingService.Parse(saved?.AnswersJson));
    }

    private async Task<ApiShirtReportResponse> BuildResponseAsync(Shirt shirt, string? baseUrl)
    {
        var ctx = await LoadAsync(shirt);
        var issued = await db.ShirtReports.AsNoTracking().FirstOrDefaultAsync(r => r.ShirtId == shirt.Id);
        var company = await db.Companies.AsNoTracking().Where(c => c.Id == shirt.CompanyId)
            .Select(c => new { c.Name, HasLogo = c.LogoFileId != null, c.PrimaryColor, c.SecondaryColor, c.ReportTemplateJson,
                c.Website, c.Phone, c.Email, c.LegalName, c.CertificateTemplateJson }).FirstAsync();
        var isIssued = issued is { Issue: > 0 };

        var issuedReport = isIssued ? JsonSerializer.Deserialize<GradingReport>(issued!.SnapshotJson, Json) : null;
        // The draft carries the issued reference (a re-issue keeps it) but no signer or date until it is signed.
        var verifyBase = await TemplateTextAsync(shirt.CompanyId, "verifyAddress", 200);
        var draft = Build(ctx, isIssued ? issued!.Reference : null, null, null, isIssued ? VerifyUrl(baseUrl, issued!.Reference, verifyBase) : null, await BrandNameAsync(shirt.CompanyId),
            await HeroImageAsync(shirt.Id));
        var differs = issuedReport is not null && (issuedReport.Kind != draft.Kind || issuedReport.Headline != draft.Headline
            || issuedReport.Sentence != draft.Sentence || !issuedReport.KeyEvidence.SequenceEqual(draft.KeyEvidence)
            || issuedReport.PhotosAsLinks != draft.PhotosAsLinks
            || HologramRow(issuedReport) != HologramRow(draft)
            || !(issuedReport.ManualReason ?? []).SequenceEqual(draft.ManualReason ?? [])
            || !(issuedReport.ManualEvidence ?? []).SequenceEqual(draft.ManualEvidence ?? [])
            // Any change to the photos or their details (a detail confirmed, a link entered) since it was issued.
            || JsonSerializer.Serialize(Comparable(issuedReport.Evidence), Json) != JsonSerializer.Serialize(Comparable(draft.Evidence), Json));

        return new ApiShirtReportResponse(
            shirt.Id, shirt.Title, shirt.CompanyId, company.Name, company.HasLogo,
            draft, issuedReport,
            isIssued ? issued!.Reference : null,
            isIssued ? issued!.IssuedUtc : null,
            issued?.Issue ?? 0,
            issued?.SignerName, issued?.SignerRole, issued?.SignatureFileId is not null, issued?.ReviewNote,
            differs,
            Blockers(ctx),
            [.. ctx.Outcome.ReviewReasons],
            isIssued ? await HistoryAsync(issued!.Id) : [],
            company.PrimaryColor, company.SecondaryColor, company.ReportTemplateJson,
            company.Website, company.Phone, company.Email, company.LegalName, company.CertificateTemplateJson,
            ctx.Answers.HologramLocation, HologramMissing(ctx.Answers));
    }

    private static string? HologramRow(GradingReport r) => r.Summary.FirstOrDefault(x => x.Label == "Hologram label")?.Value;

    // The evidence as printed: the feature ids behind the circles (kept for adjusting them) are not part of it.
    private static List<EvidencePhoto> Comparable(IReadOnlyList<EvidencePhoto> evidence) =>
        [.. evidence.Select(e => e with { Marks = [.. e.Marks.Select(m => m with { FeatureId = null })] })];

    private static GradingReport Build(GradingService.GradingContext ctx, string? reference, string? authenticatedBy, DateTime? issuedUtc, string? verifyUrl,
        string? companyName, int? shirtImageId) =>
        GradingReportBuilder.Build(new GradingReportInput(
            ctx.Shirt, ctx.Answers, ctx.Outcome, ctx.Games, ctx.Comparisons, ctx.Features,
            ctx.Run?.ScannedImages ?? 0, reference, authenticatedBy, issuedUtc, verifyUrl, companyName, shirtImageId));

    /// <summary>The shirt's main photo for the report and certificate: the one marked default, else the front, else the first.</summary>
    private Task<int?> HeroImageAsync(int shirtId) =>
        db.ShirtImages.AsNoTracking().Where(i => i.ShirtId == shirtId)
            .OrderByDescending(i => i.IsDefault).ThenByDescending(i => i.View == ShirtView.Front).ThenBy(i => i.Id)
            .Select(i => (int?)i.Id).FirstOrDefaultAsync();

    /// <summary>The hologram's place still has to be filled in. A quick opinion has no hologram (or certificate).</summary>
    internal static bool HologramMissing(GradingAnswers a) => a.Service != ReportService.QuickOpinion && string.IsNullOrWhiteSpace(a.HologramLocation);

    /// <summary>What the grading still needs before the report can be issued (empty when nothing). See also <see cref="HologramMissing"/>.</summary>
    internal static List<string> Blockers(GradingService.GradingContext ctx)
    {
        var o = ctx.Outcome;
        var a = ctx.Answers;
        var list = new List<string>();
        if (a.Service == ReportService.QuickOpinion)
        {
            if (a.QuickOpinion is null) list.Add("Give the quick opinion first: Consistent with player spec or Concerns found.");
            else if (a.QuickOpinion == QuickOpinionResult.ConcernsFound && a.QuickOpinionConcerns.Count == 0)
                list.Add("List the concerns found, so the customer knows what they are.");
        }
        else if (o.Missing.Count > 0) list.Add($"Answer every grading question first ({o.Missing.Count} still to answer).");
        else if (o.Failed) list.Add(a.Service == ReportService.SignatureOnly
            ? "The signature failed: a failed signature gets no grade, so no report or certificate is issued."
            : "The shirt failed authentication: only shirts that pass are graded and given a report or certificate.");
        else if (a.Service == ReportService.SignatureOnly && o.SignaturePassed is null) list.Add("Record the signature authenticator's result first.");
        else if (o.Grade is null && a.IsManual) list.Add("Choose the grade (or Fail) on the Grading page and say what it is based on first.");
        else if (o.Grade is null && a.Service != ReportService.SignatureOnly) list.Add("The rules can't give a grade yet: resolve the human-review points first.");
        if (SignatureCheck.Missing(a) is { Count: > 0 } sig)
            list.Add($"The signature add-on was bought: record the {string.Join(" and the ", sig).ToLowerInvariant()} first.");
        return list;
    }

    /// <summary>
    /// The name the report uses for the company in its own wording ("Physically inspected by Iconic"): the report
    /// template's short name when set, otherwise the company's name.
    /// </summary>
    private async Task<string> BrandNameAsync(int companyId) =>
        await TemplateTextAsync(companyId, "shortName", 100)
        ?? await db.Companies.AsNoTracking().Where(c => c.Id == companyId).Select(c => c.Name).FirstAsync();

    /// <summary>The company's reference prefix (report template "refPrefix", e.g. IC-), or TM-.</summary>
    private async Task<string> PrefixAsync(int companyId) =>
        (await TemplateTextAsync(companyId, "refPrefix", 10))?.ToUpperInvariant() ?? DefaultPrefix;

    /// <summary>A text setting from the company's report template (JSON owned by the web app), or null when not set.</summary>
    private async Task<string?> TemplateTextAsync(int companyId, string key, int max)
    {
        var json = await db.Companies.AsNoTracking().Where(c => c.Id == companyId).Select(c => c.ReportTemplateJson).FirstOrDefaultAsync();
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty(key, out var p)
                && p.ValueKind == JsonValueKind.String ? Text.Clean(p.GetString(), max) : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// The verification address printed on the report and in its QR code: the partner's own verify page when its report
    /// template sets one ("verifyAddress", e.g. partner.co.uk/verify), otherwise this site's.
    /// </summary>
    internal static string? VerifyUrl(string? baseUrl, string reference, string? partnerAddress = null)
    {
        var partner = (partnerAddress ?? "").Trim().TrimEnd('/');
        if (partner.Length > 0)
        {
            if (!partner.Contains("://")) partner = $"https://{partner}";
            if (Uri.TryCreate(partner, UriKind.Absolute, out var p) && (p.Scheme == Uri.UriSchemeHttps || p.Scheme == Uri.UriSchemeHttp))
                return $"{partner}/{Uri.EscapeDataString(reference)}";
        }
        return Uri.TryCreate(baseUrl, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
            ? $"{u.GetLeftPart(UriPartial.Authority)}/verify/{Uri.EscapeDataString(reference)}"
            : null;
    }
}
