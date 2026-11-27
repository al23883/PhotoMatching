using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Wornprint.Api;
using Wornprint.Core;
using Wornprint.Core.Sources;
using Wornprint.Core.Vision;
using Wornprint.Data;
using Wornprint.Data.Services;

var builder = WebApplication.CreateBuilder(args);
// Secrets (the Anthropic API key) live in appsettings.Local.json, which is git-ignored.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.Configure<ClaudeOptions>(builder.Configuration.GetSection(ClaudeOptions.Section));
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.Section));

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

builder.Services.AddSingleton<ImageLoader>();
builder.Services.AddSingleton<ClaudeVisionClient>();
builder.Services.AddSingleton<IImageSourceProvider, FolderImageSourceProvider>();
builder.Services.AddSingleton<IImageSourceProvider, GettyImagesSourceProvider>();
builder.Services.AddScoped<FingerprintService>();
builder.Services.AddScoped<LibraryIndexer>();
builder.Services.AddScoped<InvestigationRunner>();
builder.Services.AddSingleton<StoragePaths>();

builder.Services.AddSingleton(Channel.CreateUnbounded<int>());
builder.Services.AddHostedService<InvestigationWorker>();

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 200_000_000);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<WornprintDbContext>().Database.MigrateAsync();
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

app.MapAuthEndpoints();
app.MapProfileEndpoints();
app.MapCompanyEndpoints();
app.MapShirtEndpoints();
app.MapLibraryEndpoints();
app.MapRunEndpoints();
app.MapAdminEndpoints();
app.MapLookupEndpoints();
app.MapGet("/api/status", (Microsoft.Extensions.Options.IOptions<ClaudeOptions> o) => new
{
    model = o.Value.Model,
    apiKeyConfigured = !string.IsNullOrWhiteSpace(o.Value.ApiKey)
        || !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")),
});

app.MapFallbackToFile("index.html", staticFiles);

app.Run();
