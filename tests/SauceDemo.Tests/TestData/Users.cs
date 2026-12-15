using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.TestData;

/// <summary>
/// The demo accounts by the names the tests use. The values themselves live in
/// testsettings.json, so a test never carries a username or a password; this class
/// only gives them names a reader can follow.
/// </summary>
public static class Users
{
    public static UserAccount Standard => TestConfig.User("standard");

    public static UserAccount LockedOut => TestConfig.User("lockedOut");

    public static UserAccount Problem => TestConfig.User("problem");

    public static UserAccount PerformanceGlitch => TestConfig.User("performanceGlitch");
}
