using Microsoft.Extensions.DependencyInjection;
using Wornprint.Data.Services;
using Wornprint.Services.Implementations;
using Wornprint.Services.Infrastructure;
using Wornprint.Services.Interfaces;

namespace Wornprint.Services;

public static class ServiceCollectionExtensions
{
    /// <summary>Registers the service layer the API controllers call.</summary>
    public static IServiceCollection AddWornprintServices(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IFileService, FileService>();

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
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IAdminCompanyService, AdminCompanyService>();
        services.AddScoped<IAdminLookupService, AdminLookupService>();
        services.AddOptions<SpiderOptions>().BindConfiguration(SpiderOptions.Section);
        services.AddSingleton<ISpiderJob, SpiderJob>();
        services.AddScoped<IAdminDataService, AdminDataService>();
        return services;
    }
}
