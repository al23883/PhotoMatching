namespace Veriworn.API.Security;

/// <summary>How many requests a minute are answered. Bound from the "RateLimits" configuration section.</summary>
public sealed class RateLimitOptions
{
    public const string Section = "RateLimits";

    /// <summary>Sign-in, first-account and password attempts, per IP address (an office shares one).</summary>
    public int SignInPerMinute { get; set; } = 20;

    /// <summary>Reports looked up on the public verify page, per IP address, so references can't be guessed by the thousand.</summary>
    public int VerifyPerMinute { get; set; } = 60;

    /// <summary>Everything, per signed-in person (or IP address). High, as one page can show hundreds of photos.</summary>
    public int AllPerMinute { get; set; } = 3000;
}
