namespace SauceDemo.Tests.TestData;

/// <summary>
/// The test accounts Sauce Demo publishes on its own login page. They are public
/// demo credentials, not secrets, and nothing here belongs to a real system.
/// </summary>
public static class Users
{
    public const string Password = "secret_sauce";

    public const string Standard = "standard_user";

    public const string LockedOut = "locked_out_user";

    public const string Problem = "problem_user";

    public const string PerformanceGlitch = "performance_glitch_user";
}
