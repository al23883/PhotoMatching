using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Wornprint.Core.Domain;
using Wornprint.Core.Grading;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;
using Wornprint.Services.Models.Reports;

namespace Wornprint.Services.Implementations;

public sealed class ShirtReportService(
    WornprintDbContext db, GradingService grading, ImageLoader images, FileStore files, IFileService fileService, ICurrentUser currentUser) : IShirtReportService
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
            report.Reference = $"{await PrefixAsync(shirt.CompanyId)}{report.Id:D6}";
        }

        var issuedUtc = DateTime.UtcNow;
        var companyName = await db.Companies.AsNoTracking().Where(c => c.Id == shirt.CompanyId).Select(c => c.Name).FirstAsync();
        var built = Build(ctx, report.Reference, $"{signerName}, {signerRole}", issuedUtc, VerifyUrl(request.BaseUrl, report.Reference), companyName);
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
        var replacedSignature = report.SignatureFileId;
        var signatureFile = files.Add(signatureBytes, "signature.png", "image/png", StoredFileKind.ReportSignature,
            report.CompanyId, shirtId: report.ShirtId, ownerId: uid);
        report.ReviewNote = reviewNote;
        report.ImagesAnalysed = built.ImagesAnalysed;
        report.ImagesLicensed = built.ImagesLicensed;
        report.Issues.Add(new ShirtReportIssue
        {
            Issue = report.Issue, IssuedUtc = issuedUtc, Kind = report.Kind, Grade = report.Grade, SignatureResult = signatureResult,
            Headline = built.Headline ?? "", SnapshotJson = snapshot, IssuedById = uid, SignerName = signerName, SignerRole = signerRole,
            ReviewNote = reviewNote, ImagesAnalysed = built.ImagesAnalysed, ImagesLicensed = built.ImagesLicensed,
        });
        await db.SaveChangesAsync();
        report.SignatureFileId = signatureFile.Id;
        await db.SaveChangesAsync();
        await files.DeleteAsync(replacedSignature);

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
            var url = Text.Clean(l.Url, 1000);
            // http:// and https:// both accepted; a link typed without either is taken as https://.
            if (url is not null && !url.Contains("://")) url = $"https://{url.TrimStart('/')}";
            if (url is not null && !(Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)))
                return ServiceError.BadRequest($"\"{url}\" isn't a web address: links start with http:// or https://.");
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

    public async Task<ServiceResult<ApiFileResponse>> GetSignatureAsync(int shirtId)
    {
        var shirt = await grading.MyShirtAsync(shirtId);
        if (shirt is null) return ServiceError.NotFound();
        var r = await db.ShirtReports.AsNoTracking().FirstOrDefaultAsync(x => x.ShirtId == shirtId);
        return await fileService.SendAsync(r?.SignatureFileId, noCache: true);
    }

    // ---- public verification ------------------------------------------------------------------

    public async Task<ServiceResult<ApiVerifyResponse>> VerifyAsync(string reference)
    {
        var r = await IssuedAsync(reference);
        if (r is null) return ServiceError.NotFound();
        var company = await db.Companies.AsNoTracking().Where(c => c.Id == r.CompanyId)
            .Select(c => new { c.Name, HasLogo = c.LogoFileId != null, c.PrimaryColor, c.SecondaryColor, c.ReportTemplateJson }).FirstAsync();
        var report = JsonSerializer.Deserialize<GradingReport>(r.SnapshotJson, Json)!;
        return new ApiVerifyResponse(r.Reference, company.Name, company.HasLogo, report, r.IssuedUtc, r.Issue, await HistoryAsync(r.Id),
            company.PrimaryColor, company.SecondaryColor, company.ReportTemplateJson);
    }

    public async Task<ServiceResult<ApiFileResponse>> VerifyPhotoAsync(string reference, int n, string side, int? mark = null)
    {
        var r = await IssuedAsync(reference);
        if (r is null) return ServiceError.NotFound();
        var report = JsonSerializer.Deserialize<GradingReport>(r.SnapshotJson, Json)!;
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
        PreparedImage img;
        try { img = images.Crop(file, box, enhance: false, minLongEdge: 900); }
        catch (Wornprint.Core.Storage.StoredFileMissingException) { return ServiceError.NotFound(); }
        return new ApiFileResponse(img.MediaType, Content: Convert.FromBase64String(img.Base64));
    }

    public async Task<ServiceResult<ApiFileResponse>> VerifyLogoAsync(string reference)
    {
        var r = await IssuedAsync(reference);
        if (r is null) return ServiceError.NotFound();
        var logo = await db.Companies.AsNoTracking().Where(c => c.Id == r.CompanyId).Select(c => c.LogoFileId).FirstAsync();
        return await fileService.SendAsync(logo);
    }

    public async Task<ServiceResult<ApiFileResponse>> VerifySignatureAsync(string reference) =>
        await fileService.SendAsync((await IssuedAsync(reference))?.SignatureFileId, noCache: true);

    // ---- helpers ------------------------------------------------------------------------------

    /// <summary>An issued report by its reference (case and spaces ignored); null for unknown or never-issued references.</summary>
    private async Task<ShirtReport?> IssuedAsync(string reference)
    {
        var key = (reference ?? "").Trim().ToUpperInvariant();
        if (key.Length is 0 or > 40) return null;
        return await db.ShirtReports.AsNoTracking().FirstOrDefaultAsync(r => r.Reference == key && r.Issue > 0);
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
            .Select(c => new { c.Name, HasLogo = c.LogoFileId != null, c.PrimaryColor, c.SecondaryColor, c.ReportTemplateJson }).FirstAsync();
        var isIssued = issued is { Issue: > 0 };

        var issuedReport = isIssued ? JsonSerializer.Deserialize<GradingReport>(issued!.SnapshotJson, Json) : null;
        // The draft carries the issued reference (a re-issue keeps it) but no signer or date until it is signed.
        var draft = Build(ctx, isIssued ? issued!.Reference : null, null, null, isIssued ? VerifyUrl(baseUrl, issued!.Reference) : null, company.Name);
        var differs = issuedReport is not null && (issuedReport.Kind != draft.Kind || issuedReport.Headline != draft.Headline
            || issuedReport.Sentence != draft.Sentence || !issuedReport.KeyEvidence.SequenceEqual(draft.KeyEvidence)
            || issuedReport.PhotosAsLinks != draft.PhotosAsLinks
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
            company.PrimaryColor, company.SecondaryColor, company.ReportTemplateJson);
    }

    // The evidence as printed: the feature ids behind the circles (kept for adjusting them) are not part of it.
    private static List<EvidencePhoto> Comparable(IReadOnlyList<EvidencePhoto> evidence) =>
        [.. evidence.Select(e => e with { Marks = [.. e.Marks.Select(m => m with { FeatureId = null })] })];

    private static GradingReport Build(GradingService.GradingContext ctx, string? reference, string? authenticatedBy, DateTime? issuedUtc, string? verifyUrl, string? companyName) =>
        GradingReportBuilder.Build(new GradingReportInput(
            ctx.Shirt, ctx.Answers, ctx.Outcome, ctx.Games, ctx.Comparisons, ctx.Features,
            ctx.Run?.ScannedImages ?? 0, reference, authenticatedBy, issuedUtc, verifyUrl, companyName));

    /// <summary>Why the report can't be issued yet (empty when it can).</summary>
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
        else if (o.Grade is null) list.Add("The rules can't give a grade yet: resolve the human-review points first.");
        if (SignatureCheck.Missing(a) is { Count: > 0 } sig)
            list.Add($"The signature add-on was bought: record the {string.Join(" and the ", sig).ToLowerInvariant()} first.");
        return list;
    }

    /// <summary>The company's reference prefix (report template "refPrefix"), or TM-.</summary>
    private async Task<string> PrefixAsync(int companyId)
    {
        var json = await db.Companies.AsNoTracking().Where(c => c.Id == companyId).Select(c => c.ReportTemplateJson).FirstOrDefaultAsync();
        if (string.IsNullOrWhiteSpace(json)) return DefaultPrefix;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("refPrefix", out var p)
                && p.ValueKind == JsonValueKind.String && Text.Clean(p.GetString(), 10) is { } prefix ? prefix.ToUpperInvariant() : DefaultPrefix;
        }
        catch (JsonException) { return DefaultPrefix; }
    }

    /// <summary>The verification address printed on the report, from the site's own address.</summary>
    private static string? VerifyUrl(string? baseUrl, string reference) =>
        Uri.TryCreate(baseUrl, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
            ? $"{u.GetLeftPart(UriPartial.Authority)}/verify/{Uri.EscapeDataString(reference)}"
            : null;
}
