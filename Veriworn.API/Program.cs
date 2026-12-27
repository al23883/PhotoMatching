using Veriworn.API.Extensions;
using Veriworn.API.Security;
using Veriworn.Data;
using Veriworn.Services.Storage;

var builder = WebApplication.CreateBuilder(args);
// Local overrides (e.g. the connection string) live in appsettings.Local.json, which is git-ignored. The Claude API
// key is not configured here: each company sets its own under Company Settings > AI (stored encrypted, see ClaudeKeys).
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

builder.Services.AddAndConfigureDatabase(builder.Configuration);
builder.Services.AddAndConfigureAuthentication();
builder.Services.AddAndConfigureServices(builder.Configuration);
builder.Services.AddAndConfigureControllers();
builder.Services.AddAndConfigureRateLimits(builder.Configuration);
// Don't tell visitors which server software this is.
builder.WebHost.ConfigureKestrel(k => k.AddServerHeader = false);
builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 200_000_000);
// The same 200 MB limit when hosted in IIS / Azure App Service on Windows (see web.config for IIS's own limit).
builder.Services.Configure<Microsoft.AspNetCore.Builder.IISServerOptions>(o => o.MaxRequestBodySize = 200_000_000);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    // Brings the database up to date, copying any photos still on disk into it on the way (see LegacyFileImporter).
    await scope.ServiceProvider.GetRequiredService<LegacyFileImporter>().MigrateAsync();
    await DbInitializer.SeedAsync(scope.ServiceProvider);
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
app.UseSecurityHeaders();
// On the server, always use HTTPS. The redirect does nothing until the IIS site has an HTTPS binding.
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseDefaultFiles();
app.UseStaticFiles(staticFiles);

app.UseSameSiteRequests();
app.UseRequestSizeLimit();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

// An API address that doesn't exist is a 404, not the web app's page.
app.MapFallback("/api/{**rest}", () => Results.NotFound());
app.MapFallbackToFile("index.html", staticFiles);

app.Run();
