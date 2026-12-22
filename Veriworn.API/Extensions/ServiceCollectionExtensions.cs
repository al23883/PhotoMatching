using System.Text.Json.Serialization;
using System.Threading.Channels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using Veriworn.API.Helpers;
using Veriworn.API.Workers;
using Veriworn.Claude;
using Veriworn.Core.Models;
using Veriworn.Data;
using Veriworn.Getty;
using Veriworn.Mws;
using Veriworn.Services;
using Veriworn.Services.Imaging;
using Veriworn.Services.Auditing;
using Veriworn.Services.Interfaces;
using Veriworn.Services.Investigations;
using Veriworn.Services.Models.Data;
using Veriworn.Services.Sources;
using Veriworn.Services.Storage;
using Veriworn.Services.Vision;

namespace Veriworn.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAndConfigureDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<VeriwornDbContext>(o => o.UseSqlServer(configuration.GetConnectionString("Default")));

        // Encryption of stored secrets (each company's Claude API key). A fixed application name, so a key saved while the
        // API runs one way (dotnet run, Visual Studio, a published build) can still be read when it runs another: by default
        // the name comes from the folder the API starts in, and a key saved under one folder can't be read under another.
        // It keeps the product's old name on purpose: keys already saved can only be read under the name they were saved with.
        services.AddDataProtection().SetApplicationName("Wornprint");
        return services;
    }

    /// <summary>
    /// ASP.NET Core Identity with a cookie session. For an API + SPA we return 401/403 instead of redirecting to
    /// login/denied pages.
    /// </summary>
    public static IServiceCollection AddAndConfigureAuthentication(this IServiceCollection services)
    {
        services.AddIdentity<AppUser, IdentityRole>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
                o.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<VeriwornDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(o =>
        {
            o.Cookie.Name = "wp_auth";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.ExpireTimeSpan = TimeSpan.FromDays(14);
            o.SlidingExpiration = true;
            o.Events.OnValidatePrincipal = SignInCheck.ValidateAsync;
            o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
            o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
        });
        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddAndConfigureControllers(this IServiceCollection services)
    {
        services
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
        return services;
    }

    /// <summary>Registers the service layer the API controllers call, and the outside providers it uses.</summary>
    public static IServiceCollection AddAndConfigureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ClaudeOptions>(configuration.GetSection(ClaudeOptions.Section));
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.Section));
        services.Configure<SpiderOptions>(configuration.GetSection(SpiderOptions.Section));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ICurrentCompany, CurrentCompany>();   // the company in the address, opened by [CompanyAccess]

        // Files (photos, documents, logos, signatures) are kept in the database. FileStore is the one service that reads
        // and writes them; the image pipeline reads through a cached adapter over it.
        services.AddScoped<IFileStore, FileStore>();
        services.AddSingleton<IFileContentReader, DbFileContentReader>();
        services.AddScoped<LegacyFileImporter>();
        services.AddSingleton<ImageLoader>();
        services.AddScoped<IFileService, FileService>();

        // The audit log: [Audit] on the controllers' actions writes to it.
        services.AddSingleton<IAuditLog, DbAuditLog>();
        services.AddScoped<IAuditSubjects, AuditSubjects>();
        services.AddScoped<AuditNotes>();
        services.AddScoped<IShirtActivityService, ShirtActivityService>();
        services.AddScoped<IPageViewService, PageViewService>();
        services.AddScoped<IAdminAuditService, AdminAuditService>();

        // Outside providers: Claude (vision), the photo sources, and the mws.com shirt-size spider.
        services.AddSingleton<IAiCallLog, DbAiCallLog>();   // every AI request and response, in the AiLogs table
        services.AddSingleton<IClaudeVisionClient, ClaudeVisionClient>();
        services.AddScoped<IClaudeKeys, ClaudeKeys>();
        services.AddSingleton<IImageSourceProvider, FolderImageSourceProvider>();
        services.AddSingleton<IImageSourceProvider, GettyImagesSourceProvider>();
        services.AddSingleton<ISpiderJob, SpiderJob>();

        // Investigations, run in the background from a queue.
        services.AddScoped<IFingerprintService, FingerprintService>();
        services.AddScoped<ILibraryIndexer, LibraryIndexer>();
        services.AddScoped<IInvestigationRunner, InvestigationRunner>();
        services.AddSingleton(Channel.CreateUnbounded<int>());
        services.AddHostedService<InvestigationWorker>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IShirtService, ShirtService>();
        services.AddScoped<IFeatureService, FeatureService>();
        services.AddScoped<GradingService>();
        services.AddScoped<IGradingService>(sp => sp.GetRequiredService<GradingService>());
        services.AddScoped<IShirtReportService, ShirtReportService>();
        services.AddScoped<IShirtImageService, ShirtImageService>();
        services.AddScoped<ILibraryService, LibraryService>();
        services.AddScoped<ISourceImageService, SourceImageService>();
        services.AddScoped<IRunService, RunService>();
        services.AddScoped<IAccuracyService, AccuracyService>();
        services.AddScoped<IComparisonService, ComparisonService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IStatusService, StatusService>();
        services.AddScoped<IAiLogService, AiLogService>();
        services.AddScoped<IAdminOverviewService, AdminOverviewService>();
        services.AddScoped<IAdminIssuedReportService, AdminIssuedReportService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IAdminCompanyService, AdminCompanyService>();
        services.AddScoped<IAdminLookupService, AdminLookupService>();
        services.AddScoped<IAdminDataService, AdminDataService>();
        return services;
    }
}
