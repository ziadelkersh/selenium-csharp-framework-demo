using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;
using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.Drivers;

/// <summary>
/// Builds the browser the tests run in. The tests never construct a driver
/// themselves, so the browser and headless choice lives in one place.
/// Driver binaries are resolved by Selenium Manager (bundled with Selenium 4),
/// so there is no chromedriver/geckodriver to download or check in.
/// </summary>
public static class DriverFactory
{
    public static IWebDriver Create()
    {
        return TestConfig.Browser switch
        {
            "chrome" => CreateChrome(),
            "firefox" => CreateFirefox(),
            _ => throw new ArgumentException(
                $"Unsupported browser '{TestConfig.Browser}'. Set BROWSER to chrome or firefox.")
        };
    }

    private static IWebDriver CreateChrome()
    {
        var options = new ChromeOptions();

        if (TestConfig.Headless)
        {
            options.AddArgument("--headless=new");
            options.AddArgument("--window-size=1440,900");
        }

        // Needed for the containerised Linux agents CI runs on.
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--disable-gpu");

        // Keeps Chrome's own password manager from popping up over the page.
        options.AddUserProfilePreference("credentials_enable_service", false);
        options.AddUserProfilePreference("profile.password_manager_enabled", false);

        return new ChromeDriver(options);
    }

    private static IWebDriver CreateFirefox()
    {
        var options = new FirefoxOptions();

        if (TestConfig.Headless)
        {
            options.AddArgument("-headless");
            options.AddArgument("--width=1440");
            options.AddArgument("--height=900");
        }

        return new FirefoxDriver(options);
    }
}
