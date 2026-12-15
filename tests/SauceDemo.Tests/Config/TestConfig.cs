namespace SauceDemo.Tests.Config;

/// <summary>
/// Single place where the run settings are read. Everything has a default so the
/// suite runs with no setup at all; anything can be overridden with an environment
/// variable, which is what the CI workflow does.
/// </summary>
public static class TestConfig
{
    public static string BaseUrl =>
        Environment.GetEnvironmentVariable("BASE_URL") ?? "https://www.saucedemo.com";

    /// <summary>chrome (default) or firefox.</summary>
    public static string Browser =>
        (Environment.GetEnvironmentVariable("BROWSER") ?? "chrome").Trim().ToLowerInvariant();

    /// <summary>Headless by default so CI never needs a display. HEADLESS=false opens a real window locally.</summary>
    public static bool Headless =>
        !string.Equals(Environment.GetEnvironmentVariable("HEADLESS"), "false", StringComparison.OrdinalIgnoreCase);

    /// <summary>How long an explicit wait polls before failing the test.</summary>
    public static int WaitTimeoutSeconds =>
        int.TryParse(Environment.GetEnvironmentVariable("WAIT_TIMEOUT_SECONDS"), out var seconds) && seconds > 0
            ? seconds
            : 10;
}
