using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Veriworn.API.Helpers;
using Veriworn.Services.Helpers;

namespace Veriworn.API.Security;

/// <summary>Slows down anyone guessing passwords or report references, or flooding the site.</summary>
public static class RateLimits
{
    public const string SignIn = "sign-in";
    public const string Verify = "verify";
    public const string TooMany = "Too many attempts. Wait a minute, then try again.";

    public static IServiceCollection AddAndConfigureRateLimits(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RateLimitOptions>(configuration.GetSection(RateLimitOptions.Section));
        return services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.OnRejected = async (rejected, ct) =>
            {
                rejected.HttpContext.Response.Headers.RetryAfter = "60";
                await rejected.HttpContext.Response.WriteAsJsonAsync(TooMany, ct);
            };
            o.AddPolicy(SignIn, http => PerMinute(Address(http), Limits(http).SignInPerMinute));
            o.AddPolicy(Verify, http => PerMinute(Address(http), Limits(http).VerifyPerMinute));
            o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
                PerMinute(http.User.Uid() ?? Address(http), Limits(http).AllPerMinute));
        });
    }

    private static RateLimitOptions Limits(HttpContext http) => http.RequestServices.GetRequiredService<IOptions<RateLimitOptions>>().Value;

    private static string Address(HttpContext http) => RequestDetails.IpAddress(http) ?? "unknown";

    private static RateLimitPartition<string> PerMinute(string who, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(who, _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
}
