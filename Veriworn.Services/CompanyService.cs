using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Veriworn.Core.Enum;
using Veriworn.Core.Helpers;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services.Helpers;
using Veriworn.Services.Imaging;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Models.Companies;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.Services;

public sealed partial class CompanyService(
    VeriwornDbContext db, UserManager<AppUser> users, ICurrentUser currentUser, IClaudeKeys claudeKeys, IFileStore files, IFileService fileService) : ICompanyService
{
    private const long MaxUpload = 5 * 1024 * 1024;
    private const int MaxLogoEdge = 1200;
    private const int MaxTemplateChars = 200_000;
    private const int MaxAppStyleChars = 4_000;
    private const string UnknownRole = "Choose a role from the list.";
    private const string NeedsAdmin = "A company needs at least one Company Admin. Make someone else one first.";

    // ------------------------------------------------------------------ the user's companies

    public async Task<List<ApiMyCompanyResponse>> GetMyCompaniesAsync(string? uid, bool isSiteAdmin) =>
        (await db.Companies.Where(c => isSiteAdmin || c.Members.Any(m => m.UserId == uid)).OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Id, c.Slug, c.Name, c.Tagline, HasLogo = c.LogoFileId != null, c.LogoUpdatedUtc, c.PrimaryColor, c.SecondaryColor, c.AppStyleJson,
                Role = c.Members.Where(m => m.UserId == uid).Select(m => (CompanyRole?)m.Role).FirstOrDefault(),
                Shirts = db.Shirts.Count(s => s.CompanyId == c.Id), Results = db.Runs.Count(r => r.CompanyId == c.Id),
                Members = c.Members.Count,
            })
            .ToListAsync())
        .Select(c => new ApiMyCompanyResponse(c.Id, c.Slug, c.Name, c.Tagline, isSiteAdmin ? CompanyRole.CompanyAdmin : c.Role!.Value,
            c.HasLogo, c.LogoUpdatedUtc?.Ticks, c.PrimaryColor, c.SecondaryColor, CompanyMapper.ParseJson(c.AppStyleJson), c.Shirts, c.Results, c.Members))
        .ToList();

    public Task<List<ApiMyCompanyResponse>> ListMineAsync() => GetMyCompaniesAsync(currentUser.Id, currentUser.IsSiteAdmin);

    public async Task<ServiceResult<ApiCompanyCreatedResponse>> CreateAsync(ApiCreateCompanyRequest request)
    {
        if (!currentUser.IsSiteAdmin) return ServiceError.Forbidden();
        var name = Text.Clean(request.Name, 200);
        if (name is null) return ServiceError.BadRequest("Give the company a name.");
        var c = await db.CreateCompanyAsync(name, currentUser.Id!);
        return new ApiCompanyCreatedResponse(c.Id, c.Slug, c.Name);
    }

    // ------------------------------------------------------------------ settings

    public async Task<ServiceResult<ApiCompanySettingsResponse>> GetSettingsAsync(int id)
    {
        if (await AccessAsync(id) is not { } access) return ServiceError.NotFound();
        var c = await db.Companies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        return c.ToSettings(access);
    }

    public async Task<ServiceResult<ApiCompanySettingsResponse>> UpdateAsync(int id, ApiUpdateCompanyRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        var name = Text.Clean(request.Name, 200);
        if (name is null) return ServiceError.BadRequest("The company needs a name.");
        if (!IsColour(request.PrimaryColor) || !IsColour(request.SecondaryColor))
            return ServiceError.BadRequest("Colours must be hex values like #123D26.");
        const string slugTaken = "Another company already uses that web address name.";
        // The name in the company's web address. Not sent: it stays as it is.
        if (request.Slug?.Trim().ToLowerInvariant() is { } slug && slug != c.Slug)
        {
            if (CompanySlug.Problem(slug) is { } problem) return ServiceError.BadRequest(problem);
            if (await db.Companies.AnyAsync(x => x.Slug == slug && x.Id != id)) return ServiceError.BadRequest(slugTaken);
            c.Slug = slug;
        }
        c.Apply(name, request);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) when (db.Companies.Any(x => x.Slug == c.Slug && x.Id != id))
        {
            // Someone else took it between the check and the save; the database's unique index refused the second one.
            return ServiceError.BadRequest(slugTaken);
        }
        return await SettingsAsync(c);
    }

    public async Task<ServiceResult<ApiCompanySettingsResponse>> UpdateTemplatesAsync(int id, ApiCompanyTemplatesRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        static string? Raw(JsonElement? e) => e is { ValueKind: JsonValueKind.Object } v ? v.GetRawText() : null;
        var report = Raw(request.Report);
        var cert = Raw(request.Certificate);
        if ((report?.Length ?? 0) > MaxTemplateChars || (cert?.Length ?? 0) > MaxTemplateChars)
            return ServiceError.BadRequest("The template is too large to save.");
        if (request.Report.HasValue) c.ReportTemplateJson = report;
        if (request.Certificate.HasValue) c.CertificateTemplateJson = cert;
        await db.SaveChangesAsync();
        return await SettingsAsync(c);
    }

    public async Task<ServiceResult<ApiCompanySettingsResponse>> UpdateAppStyleAsync(int id, ApiCompanyAppStyleRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        var json = request.AppStyle is { ValueKind: JsonValueKind.Object } v ? v.GetRawText() : null;
        if (json?.Length > MaxAppStyleChars) return ServiceError.BadRequest("The style is too large to save.");
        c.AppStyleJson = json;
        await db.SaveChangesAsync();
        return await SettingsAsync(c);
    }

    // ------------------------------------------------------------------ AI (the company's Claude API key)

    public async Task<ServiceResult<ApiCompanySettingsResponse>> SetClaudeKeyAsync(int id, ApiClaudeKeyRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        var key = request.ApiKey?.Trim() ?? "";
        if (!ClaudeKeyShape().IsMatch(key))
            return ServiceError.BadRequest("That doesn't look like a Claude API key. It starts with \"sk-ant-\" (copy it from the Claude Console).");
        (c.ClaudeApiKeyProtected, c.ClaudeApiKeyHint) = claudeKeys.Protect(key);
        c.ClaudeApiKeyUpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await SettingsAsync(c);
    }

    public async Task<ServiceResult<ApiCompanySettingsResponse>> DeleteClaudeKeyAsync(int id)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        c.ClaudeApiKeyProtected = null;
        c.ClaudeApiKeyHint = null;
        c.ClaudeApiKeyUpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return await SettingsAsync(c);
    }

    // ------------------------------------------------------------------ logo

    public async Task<ServiceResult<ApiFileResponse>> GetLogoAsync(int id)
    {
        if (await AccessAsync(id) is null) return ServiceError.NotFound();
        var logo = await db.Companies.Where(x => x.Id == id).Select(x => x.LogoFileId).FirstOrDefaultAsync();
        return await fileService.SendAsync(logo, noCache: true);
    }

    public async Task<ServiceResult<ApiCompanySettingsResponse>> UploadLogoAsync(int id, ApiUploadLogoRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        var file = request.File;
        if (file is null || file.Length == 0) return ServiceError.BadRequest("Choose an image file to upload.");
        if (file.Length > MaxUpload) return ServiceError.BadRequest("That image is too large. Please use one under 5 MB.");
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);
        var (png, error) = BrandingImage.Prepare(ms.ToArray(), MaxLogoEdge, removeBackground: false);
        if (png is null) return ServiceError.BadRequest(error ?? "That image couldn't be used.");
        var old = c.LogoFileId;
        var stored = files.Add(png, file.FileName, "image/png", StoredFileKind.CompanyLogo, c.Id, ownerId: currentUser.Id);
        await db.SaveChangesAsync();
        c.LogoFileId = stored.Id;
        c.LogoUpdatedUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await files.DeleteAsync(old);
        return await SettingsAsync(c);
    }

    public async Task<ServiceResult<ApiCompanySettingsResponse>> DeleteLogoAsync(int id)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var c = await db.Companies.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return ServiceError.NotFound();
        var old = c.LogoFileId;
        c.LogoFileId = null;
        c.LogoUpdatedUtc = null;
        await db.SaveChangesAsync();
        await files.DeleteAsync(old);
        return await SettingsAsync(c);
    }

    // ------------------------------------------------------------------ members

    public async Task<ServiceResult<List<ApiCompanyMemberResponse>>> ListMembersAsync(int id)
    {
        if (await AccessAsync(id) is null) return ServiceError.NotFound();
        return await MembersAsync(id);
    }

    public async Task<ServiceResult<List<ApiCompanyMemberResponse>>> AddMemberAsync(int id, ApiAddMemberRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        if (!Enum.IsDefined(request.Role)) return ServiceError.BadRequest(UnknownRole);
        var target = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (target is null) return ServiceError.BadRequest("There's no account with that email. Ask an administrator to create one first, then add them here.");
        if (await db.IsMemberAsync(target.Id, id)) return ServiceError.BadRequest("They're already a member of this company.");
        db.CompanyMembers.Add(new CompanyMember { CompanyId = id, UserId = target.Id, Role = request.Role });
        await db.SaveChangesAsync();
        return await MembersAsync(id);
    }

    public async Task<ServiceResult<List<ApiCompanyMemberResponse>>> UpdateMemberRoleAsync(int id, string userId, ApiMemberRoleRequest request)
    {
        if (!CompanyMapper.CanManage(await AccessAsync(id))) return ServiceError.Forbidden();
        var m = await db.CompanyMembers.FirstOrDefaultAsync(x => x.CompanyId == id && x.UserId == userId);
        if (m is null) return ServiceError.NotFound();
        if (!Enum.IsDefined(request.Role)) return ServiceError.BadRequest(UnknownRole);
        if (m.Role == CompanyRole.CompanyAdmin && request.Role != CompanyRole.CompanyAdmin && await AdminCountAsync(id) <= 1)
            return ServiceError.BadRequest(NeedsAdmin);
        m.Role = request.Role;
        await db.SaveChangesAsync();
        return await MembersAsync(id);
    }

    public async Task<ServiceResult<List<ApiCompanyMemberResponse>>> RemoveMemberAsync(int id, string userId)
    {
        var access = await AccessAsync(id);
        var self = userId == currentUser.Id;
        if (access is null) return ServiceError.NotFound();
        if (!self && !CompanyMapper.CanManage(access)) return ServiceError.Forbidden();
        var m = await db.CompanyMembers.FirstOrDefaultAsync(x => x.CompanyId == id && x.UserId == userId);
        if (m is null) return ServiceError.NotFound();
        if (m.Role == CompanyRole.CompanyAdmin && await AdminCountAsync(id) <= 1)
            return ServiceError.BadRequest(NeedsAdmin);
        if (await db.CompanyMembers.CountAsync(x => x.UserId == userId) <= 1)
            return ServiceError.BadRequest(self ? "You can't leave your only company." : "That's their only company. Everyone must belong to at least one.");
        db.CompanyMembers.Remove(m);
        await db.SaveChangesAsync();
        return await MembersAsync(id);
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        if (!currentUser.IsSiteAdmin) return ServiceError.Forbidden();
        if (await db.Shirts.AnyAsync(s => s.CompanyId == id) || await db.Libraries.AnyAsync(l => l.CompanyId == id) || await db.Runs.AnyAsync(r => r.CompanyId == id))
            return ServiceError.BadRequest("Only an empty company can be deleted. Delete its shirts, photo libraries and reports first.");
        var stranded = await db.CompanyMembers.Where(m => m.CompanyId == id)
            .Where(m => !db.CompanyMembers.Any(o => o.UserId == m.UserId && o.CompanyId != id)).CountAsync();
        if (stranded > 0) return ServiceError.BadRequest($"{stranded} member{(stranded == 1 ? " has" : "s have")} no other company. Everyone must belong to at least one.");
        await db.Companies.Where(c => c.Id == id).ExecuteDeleteAsync();
        return ServiceResult.Success();
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// The caller's role in the company, or null if they can't see it. Site admins have full access to
    /// every company, whatever their own role in it.
    /// </summary>
    private async Task<CompanyRole?> AccessAsync(int id)
    {
        if (currentUser.IsSiteAdmin) return await db.Companies.AnyAsync(c => c.Id == id) ? CompanyRole.CompanyAdmin : null;
        return await db.RoleInAsync(currentUser.Id, id);
    }

    /// <summary>The company's settings as the caller sees them (after a change they were allowed to make).</summary>
    private async Task<ApiCompanySettingsResponse> SettingsAsync(Company c) => c.ToSettings((await AccessAsync(c.Id))!.Value);

    private Task<int> AdminCountAsync(int id) =>
        db.CompanyMembers.CountAsync(m => m.CompanyId == id && m.Role == CompanyRole.CompanyAdmin);

    private Task<List<ApiCompanyMemberResponse>> MembersAsync(int id) =>
        db.CompanyMembers.Where(m => m.CompanyId == id)
            .OrderBy(m => m.Role == CompanyRole.CompanyAdmin ? 0 : 1).ThenBy(m => m.User!.Email)
            .Select(CompanyMapper.ToMember)
            .ToListAsync();

    private static bool IsColour(string? s) => string.IsNullOrWhiteSpace(s) || HexColour().IsMatch(s.Trim());

    [GeneratedRegex("^#([0-9a-fA-F]{6}|[0-9a-fA-F]{8})$")]
    private static partial Regex HexColour();

    [GeneratedRegex("^sk-ant-[A-Za-z0-9_-]{20,400}$")]
    private static partial Regex ClaudeKeyShape();
}
