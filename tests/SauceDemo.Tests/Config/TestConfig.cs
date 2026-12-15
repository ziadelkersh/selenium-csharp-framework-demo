using System.Text.Json;

namespace SauceDemo.Tests.Config;

/// <summary>An account a test signs in with. The values come from testsettings.json.</summary>
public sealed record UserAccount(string Username, string Password);

/// <summary>What gets typed into the checkout form.</summary>
public sealed record CustomerDetails(string FirstName, string LastName, string PostalCode);

/// <summary>Every wait and retry budget in the framework, in seconds unless the name says otherwise.</summary>
public sealed record TimeoutSettings(
    int WaitSeconds,
    int PageLoadSeconds,
    int NavigationSeconds,
    int ClickAttempts,
    int CartUpdateSeconds);

/// <summary>
/// The single seam between the tests and the run's settings. Nothing else in the
/// project reads a file or an environment variable.
///
/// Precedence, highest first:
///   1. an environment variable (BASE_URL, BROWSER, HEADLESS, WAIT_TIMEOUT_SECONDS,
///      PAGE_LOAD_TIMEOUT_SECONDS, NAVIGATION_TIMEOUT_SECONDS, CLICK_ATTEMPTS,
///      CART_UPDATE_TIMEOUT_SECONDS) - what CI uses;
///   2. testsettings.json, copied next to the test binary, or the file named by
///      TEST_SETTINGS_FILE - what a person edits locally;
///   3. the defaults built into this class, so the suite still runs with no file at all.
///
/// Everything is read once, on first use.
/// </summary>
public static class TestConfig
{
    private const string SettingsFileName = "testsettings.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly RunSettings Settings = Load();

    /// <summary>The site under test. Never hardcode this in a test or a page object.</summary>
    public static string BaseUrl => Settings.BaseUrl;

    /// <summary>chrome (default) or firefox.</summary>
    public static string Browser => Settings.Browser.Trim().ToLowerInvariant();

    /// <summary>Headless by default so CI never needs a display. HEADLESS=false opens a real window locally.</summary>
    public static bool Headless => Settings.Headless;

    /// <summary>Every wait and retry budget, in one object.</summary>
    public static TimeoutSettings Timeouts => Settings.Timeouts;

    /// <summary>How long an explicit wait polls before failing the test.</summary>
    public static int WaitTimeoutSeconds => Settings.Timeouts.WaitSeconds;

    /// <summary>What the checkout form gets typed into it.</summary>
    public static CustomerDetails Customer => Settings.Customer;

    /// <summary>
    /// Looks up a demo account by the name used in testsettings.json
    /// ("standard", "lockedOut", "problem", "performanceGlitch").
    /// </summary>
    public static UserAccount User(string name) =>
        Settings.Users.TryGetValue(name, out var account)
            ? new UserAccount(account.Username, account.Password)
            : throw new InvalidOperationException(
                $"No user '{name}' in {SettingsFileName}. Known users: {string.Join(", ", Settings.Users.Keys)}.");

    /// <summary>
    /// Resolves a page path against the base URL. Page objects use this instead of
    /// building URLs themselves, so the host lives in exactly one place.
    /// </summary>
    public static Uri Url(string relativePath) => new(new Uri(BaseUrl), relativePath);

    private static RunSettings Load()
    {
        var settings = ReadSettingsFile() ?? new RunSettings();
        ApplyEnvironmentOverrides(settings);
        return settings;
    }

    private static RunSettings? ReadSettingsFile()
    {
        var configured = Environment.GetEnvironmentVariable("TEST_SETTINGS_FILE");

        if (!string.IsNullOrWhiteSpace(configured))
        {
            // An explicit path that does not exist is a mistake worth failing on, not a
            // reason to quietly run with different settings than the caller asked for.
            if (!File.Exists(configured))
            {
                throw new FileNotFoundException(
                    $"TEST_SETTINGS_FILE points at '{configured}', which does not exist.", configured);
            }

            return Parse(configured);
        }

        var defaultPath = Path.Combine(AppContext.BaseDirectory, SettingsFileName);
        return File.Exists(defaultPath) ? Parse(defaultPath) : null;
    }

    private static RunSettings Parse(string path) =>
        JsonSerializer.Deserialize<RunSettings>(File.ReadAllText(path), JsonOptions)
        ?? throw new InvalidOperationException($"{path} is empty or not a settings object.");

    private static void ApplyEnvironmentOverrides(RunSettings settings)
    {
        if (Read("BASE_URL") is { } baseUrl)
        {
            settings.BaseUrl = baseUrl;
        }

        if (Read("BROWSER") is { } browser)
        {
            settings.Browser = browser;
        }

        if (Read("HEADLESS") is { } headless)
        {
            settings.Headless = !string.Equals(headless, "false", StringComparison.OrdinalIgnoreCase);
        }

        settings.Timeouts = settings.Timeouts with
        {
            WaitSeconds = ReadPositiveInt("WAIT_TIMEOUT_SECONDS") ?? settings.Timeouts.WaitSeconds,
            PageLoadSeconds = ReadPositiveInt("PAGE_LOAD_TIMEOUT_SECONDS") ?? settings.Timeouts.PageLoadSeconds,
            NavigationSeconds = ReadPositiveInt("NAVIGATION_TIMEOUT_SECONDS") ?? settings.Timeouts.NavigationSeconds,
            ClickAttempts = ReadPositiveInt("CLICK_ATTEMPTS") ?? settings.Timeouts.ClickAttempts,
            CartUpdateSeconds = ReadPositiveInt("CART_UPDATE_TIMEOUT_SECONDS") ?? settings.Timeouts.CartUpdateSeconds
        };
    }

    private static string? Read(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static int? ReadPositiveInt(string name) =>
        int.TryParse(Read(name), out var value) && value > 0 ? value : null;

    /// <summary>The shape of testsettings.json. Only this class sees it.</summary>
    private sealed class RunSettings
    {
        public string BaseUrl { get; set; } = "https://www.saucedemo.com";

        public string Browser { get; set; } = "chrome";

        public bool Headless { get; set; } = true;

        public TimeoutSettings Timeouts { get; set; } = new(10, 30, 3, 3, 5);

        public Dictionary<string, UserSettings> Users { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public CustomerDetails Customer { get; set; } = new("Test", "User", "00000");
    }

    /// <summary>The JSON shape of one account, kept separate from the record the tests use.</summary>
    private sealed class UserSettings
    {
        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;
    }
}
