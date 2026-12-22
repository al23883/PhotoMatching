using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Veriworn.Core.Enum;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Services;
using Veriworn.Services.Models.Common;
using Veriworn.Services.Models.Companies;
using Veriworn.Services.Storage;

namespace Veriworn.Tests;

/// <summary>The three roles: a site Admin changes any company, a Company Admin their own, and a User none.</summary>
public sealed class CompanyAdminTests : IDisposable
{
    private const int Own = 1;
    private const int Other = 2;
    private readonly ServiceProvider _services;
    private readonly VeriwornDbContext _db;

    // Company 1 has a Company Admin (cat) and a User (uma). Company 2 is someone else's. Root, the site admin, is only a User in
    // company 1 and isn't in company 2 at all.
    public CompanyAdminTests()
    {
        var name = Guid.NewGuid().ToString();
        var services = new ServiceCollection().AddLogging().AddDbContext<VeriwornDbContext>(o => o.UseInMemoryDatabase(name));
        services.AddIdentityCore<AppUser>().AddEntityFrameworkStores<VeriwornDbContext>();
        _services = services.BuildServiceProvider();
        _db = _services.GetRequiredService<VeriwornDbContext>();
        foreach (var id in new[] { "root", "cat", "uma", "outsider" })
            _db.Users.Add(new AppUser { Id = id, UserName = id, Email = $"{id}@example.test", NormalizedEmail = $"{id}@example.test".ToUpperInvariant() });
        _db.Companies.AddRange(
            new Company
            {
                Id = Own, Name = "Iconic", Slug = "iconic", Phone = "123", Members =
                [
                    new() { UserId = "cat", Role = CompanyRole.CompanyAdmin }, new() { UserId = "uma", Role = CompanyRole.User },
                    new() { UserId = "root", Role = CompanyRole.User },
                ],
            },
            new Company { Id = Other, Name = "Other", Slug = "other", PrimaryColor = "#111111", Members = [new() { UserId = "outsider", Role = CompanyRole.CompanyAdmin }] });
        _db.SaveChanges();
    }

    public void Dispose() => _services.Dispose();

    private static FakeCurrentUser Me(string user) => new(user, siteAdmin: user == "root");

    private CompanyService As(string user)
    {
        var me = Me(user);
        var files = new FileStore(_db);
        return new CompanyService(_db, _services.GetRequiredService<UserManager<AppUser>>(), me, new FakeClaudeKeys(), files,
            new FileService(_db, files, me, new CurrentCompany(_db, me)));
    }

    private const string Key = "sk-ant-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private static JsonElement Json(string s) => JsonDocument.Parse(s).RootElement;

    private static ApiUploadLogoRequest Logo()
    {
        using var bmp = new SKBitmap(20, 20);
        bmp.Erase(SKColors.Green);
        using var img = SKImage.FromBitmap(bmp);
        var png = img.Encode(SKEncodedImageFormat.Png, 100).ToArray();
        return new(new FormFile(new MemoryStream(png), 0, png.Length, "file", "logo.png"));
    }

    /// <summary>Every change to a company's settings and members, tried on one company; the errors, null where it was allowed.</summary>
    private static async Task<ServiceError?[]> ChangeEverythingAsync(CompanyService s, int id, string member, string newcomer) =>
    [
        (await s.UpdateAsync(id, new("Renamed", null, null, null, null, "999", null, null, "#123d26", "#ABCDEF"))).Error,
        (await s.UploadLogoAsync(id, Logo())).Error,
        (await s.UpdateAppStyleAsync(id, new(Json("""{"menu":{}}""")))).Error,
        (await s.UpdateTemplatesAsync(id, new(Json("""{"kicker":"Hello"}"""), null))).Error,
        (await s.UpdateTemplatesAsync(id, new(null, Json("""{"title":"Cert"}""")))).Error,
        (await s.SetClaudeKeyAsync(id, new(Key))).Error,
        (await s.AddMemberAsync(id, new($"{newcomer}@example.test"))).Error,
        (await s.UpdateMemberRoleAsync(id, member, new(CompanyRole.CompanyAdmin))).Error,
    ];

    private Task<Company> CompanyAsync(int id) => _db.Companies.AsNoTracking().Include(c => c.Members).SingleAsync(c => c.Id == id);

    private async Task<CompanyRole?> RoleAsync(int company, string user) => (await CompanyAsync(company)).Members.SingleOrDefault(m => m.UserId == user)?.Role;

    [Theory]
    [InlineData("cat")]
    [InlineData("root")] // only a User there, but the site admin
    public async Task A_company_admin_and_the_site_admin_change_everything_in_the_company(string user)
    {
        Assert.All(await ChangeEverythingAsync(As(user), Own, member: "uma", newcomer: "outsider"), Assert.Null);
        var c = await CompanyAsync(Own);
        Assert.Equal(("Renamed", "999", "#123D26", "#ABCDEF"), (c.Name, c.Phone, c.PrimaryColor, c.SecondaryColor));
        Assert.NotNull(c.LogoFileId);
        Assert.Contains("menu", c.AppStyleJson);
        Assert.Contains("Hello", c.ReportTemplateJson);
        Assert.Contains("Cert", c.CertificateTemplateJson);
        Assert.NotNull(c.ClaudeApiKeyProtected);
        Assert.Equal((CompanyRole.CompanyAdmin, CompanyRole.User), (await RoleAsync(Own, "uma"), await RoleAsync(Own, "outsider")));
        Assert.Null((await As(user).DeleteClaudeKeyAsync(Own)).Error);
        Assert.Null((await CompanyAsync(Own)).ClaudeApiKeyProtected);
    }

    [Fact]
    public async Task The_site_admin_changes_a_company_they_are_not_in() =>
        Assert.All(await ChangeEverythingAsync(As("root"), Other, member: "outsider", newcomer: "uma"), Assert.Null);

    [Theory]
    [InlineData("uma", Own, "cat", "outsider")]     // a User, in their own company
    [InlineData("cat", Other, "outsider", "uma")]   // a Company Admin, in another company
    [InlineData("uma", Other, "outsider", "cat")]
    public async Task Users_and_company_admins_of_other_companies_change_nothing(string user, int company, string member, string newcomer)
    {
        var before = await CompanyAsync(company);
        Assert.All(await ChangeEverythingAsync(As(user), company, member, newcomer), e => Assert.Equal(ServiceErrorKind.Forbidden, e?.Kind));
        Assert.Equal(ServiceErrorKind.Forbidden, (await As(user).DeleteLogoAsync(company)).Error?.Kind);
        Assert.Equal(ServiceErrorKind.Forbidden, (await As(user).DeleteClaudeKeyAsync(company)).Error?.Kind);
        Assert.NotNull((await As(user).RemoveMemberAsync(company, member)).Error);
        var after = await CompanyAsync(company);
        Assert.Equal((before.Name, before.PrimaryColor, before.Phone), (after.Name, after.PrimaryColor, after.Phone));
        Assert.Null(after.LogoFileId);
        Assert.Null(after.AppStyleJson);
        Assert.Null(after.ReportTemplateJson);
        Assert.Null(after.CertificateTemplateJson);
        Assert.Null(after.ClaudeApiKeyProtected);
        Assert.Equal(before.Members.Select(m => (m.UserId, m.Role)).Order(), after.Members.Select(m => (m.UserId, m.Role)).Order());
    }

    [Fact]
    public async Task Being_company_admin_of_one_company_gives_nothing_extra_in_another_they_use()
    {
        _db.CompanyMembers.Add(new CompanyMember { CompanyId = Other, UserId = "cat", Role = CompanyRole.User });
        await _db.SaveChangesAsync();
        Assert.All(await ChangeEverythingAsync(As("cat"), Other, "outsider", "uma"), e => Assert.Equal(ServiceErrorKind.Forbidden, e?.Kind));
    }

    [Fact]
    public async Task A_user_cannot_make_themselves_a_company_admin()
    {
        Assert.Equal(ServiceErrorKind.Forbidden, (await As("uma").UpdateMemberRoleAsync(Own, "uma", new(CompanyRole.CompanyAdmin))).Error?.Kind);
        Assert.Equal(CompanyRole.User, await RoleAsync(Own, "uma"));
    }

    [Fact]
    public async Task The_last_company_admin_cannot_step_down_or_leave()
    {
        Assert.Equal(ServiceErrorKind.BadRequest, (await As("cat").UpdateMemberRoleAsync(Own, "cat", new(CompanyRole.User))).Error?.Kind);
        Assert.Equal(ServiceErrorKind.BadRequest, (await As("cat").RemoveMemberAsync(Own, "cat")).Error?.Kind);
        Assert.Null((await As("cat").UpdateMemberRoleAsync(Own, "uma", new(CompanyRole.CompanyAdmin))).Error);
        Assert.Null((await As("cat").UpdateMemberRoleAsync(Own, "cat", new(CompanyRole.User))).Error);
    }

    [Theory]
    [InlineData("cat")]
    [InlineData("uma")]
    public async Task Only_the_site_admin_deletes_a_company(string user)
    {
        Assert.Equal(ServiceErrorKind.Forbidden, (await As(user).DeleteAsync(Own)).Error?.Kind);
        // The site admin gets past the role check, to the rule that members mustn't be left with no company.
        Assert.Equal(ServiceErrorKind.BadRequest, (await As("root").DeleteAsync(Own)).Error?.Kind);
    }

    [Fact]
    public async Task Only_the_site_admin_creates_a_company()
    {
        foreach (var user in new[] { "cat", "uma" })
            Assert.Equal(ServiceErrorKind.Forbidden, (await As(user).CreateAsync(new("New"))).Error?.Kind);
        Assert.Equal(2, await _db.Companies.CountAsync());
        var made = (await As("root").CreateAsync(new("New"))).Value!;
        Assert.Equal(CompanyRole.CompanyAdmin, await RoleAsync(made.Id, "root"));
    }

    [Theory]
    [InlineData("root", true)]
    [InlineData("cat", true)]
    [InlineData("uma", false)]
    public async Task Users_see_the_settings_but_not_the_key_hint(string user, bool manages)
    {
        Assert.Null((await As("cat").SetClaudeKeyAsync(Own, new(Key))).Error);
        var s = (await As(user).GetSettingsAsync(Own)).Value!;
        Assert.Equal(manages, s.CanManage);
        Assert.Equal(manages, s.ClaudeApiKeyHint is not null);
    }

    [Fact]
    public async Task The_site_admin_lists_every_company_and_everyone_else_their_own()
    {
        Assert.Equal([("iconic", CompanyRole.CompanyAdmin), ("other", CompanyRole.CompanyAdmin)], (await As("root").ListMineAsync()).Select(c => (c.Slug, c.Role)));
        Assert.Equal([("iconic", CompanyRole.CompanyAdmin)], (await As("cat").ListMineAsync()).Select(c => (c.Slug, c.Role)));
        Assert.Equal([("iconic", CompanyRole.User)], (await As("uma").ListMineAsync()).Select(c => (c.Slug, c.Role)));
    }
}
