using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using System.Threading.Channels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using Wornprint.Api.Infrastructure;
using Wornprint.Api.Workers;
using Wornprint.Core;
using Wornprint.Core.Sources;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;
using Wornprint.Services;

var builder = WebApplication.CreateBuilder(args);
// Local overrides (e.g. the connection string) live in appsettings.Local.json, which is git-ignored. The Claude API
// key is not configured here: each company sets its own under Company Settings > AI (stored encrypted, see ClaudeKeys).
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.Configure<ClaudeOptions>(builder.Configuration.GetSection(ClaudeOptions.Section));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.Section));
// Encryption of stored secrets (each company's Claude API key). A fixed application name, so a key saved while the
// API runs one way (dotnet run, Visual Studio, a published build) can still be read when it runs another: by default
// the name comes from the folder the API starts in, and a key saved under one folder can't be read under another.
builder.Services.AddDataProtection().SetApplicationName("Wornprint");

builder.Services.AddDbContext<WornprintDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Authentication: ASP.NET Core Identity with a cookie session. For an API + SPA we return 401/403
// instead of redirecting to login/denied pages.
builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
    {
        o.User.RequireUniqueEmail = true;
        o.Password.RequiredLength = 8;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequireUppercase = false;
        o.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<WornprintDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "wp_auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});
builder.Services.AddAuthorization();

// Files (photos, documents, logos, signatures) are kept in the database. FileStore is the one service that reads and
// writes them; the image pipeline reads through a cached adapter over it.
builder.Services.AddScoped<FileStore>();
builder.Services.AddSingleton<Wornprint.Core.Storage.IFileContentReader, DbFileContentReader>();
builder.Services.AddScoped<LegacyFileImporter>();
builder.Services.AddSingleton<ImageLoader>();
builder.Services.AddSingleton<IAiCallLog, DbAiCallLog>();   // every AI request and response, in the AiLogs table
builder.Services.AddSingleton<ClaudeVisionClient>();
builder.Services.AddSingleton<IImageSourceProvider, FolderImageSourceProvider>();
builder.Services.AddSingleton<IImageSourceProvider, GettyImagesSourceProvider>();
builder.Services.AddScoped<ClaudeKeys>();
builder.Services.AddScoped<FingerprintService>();
builder.Services.AddScoped<LibraryIndexer>();
builder.Services.AddScoped<InvestigationRunner>();
builder.Services.AddWornprintServices();

builder.Services.AddSingleton(Channel.CreateUnbounded<int>());
builder.Services.AddHostedService<InvestigationWorker>();

builder.Services
    .AddControllers(o =>
    {
        // Request records use non-nullable strings, but the services validate them (e.g. a blank title becomes
        // "Untitled shirt"), so don't turn them into automatic [Required] checks.
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        // Error messages go out as JSON strings, as the web app has always received them.
        o.OutputFormatters.RemoveType<StringOutputFormatter>();
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    // A bare 404/401 stays an empty response rather than a problem-details body.
    .ConfigureApiBehaviorOptions(o => o.SuppressMapClientErrors = true);
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 200_000_000);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Brings the database up to date, copying any photos still on disk into it on the way (see LegacyFileImporter).
    await scope.ServiceProvider.GetRequiredService<LegacyFileImporter>().MigrateAsync();
    await Seeder.SeedAsync(scope.ServiceProvider);
}

// index.html must always be re-checked so a new build (with new hashed asset names) shows up on refresh;
// the hashed files under /assets can be cached for good.
var staticFiles = new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var h = ctx.Context.Response.Headers;
        if (ctx.File.Name.Equals("index.html", StringComparison.OrdinalIgnoreCase)) h.CacheControl = "no-cache, no-store, must-revalidate";
        else if (ctx.Context.Request.Path.StartsWithSegments("/assets")) h.CacheControl = "public, max-age=31536000, immutable";
    },
};
app.UseDefaultFiles();
app.UseStaticFiles(staticFiles);

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapFallbackToFile("index.html", staticFiles);

app.Run();
