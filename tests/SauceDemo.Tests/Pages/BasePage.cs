using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.Pages;

/// <summary>
/// Shared behaviour for every page object: the explicit-wait helpers and the few
/// actions that are the same everywhere. No Thread.Sleep anywhere in this project -
/// each helper waits for the actual condition it needs.
///
/// A page object hands its own route to the constructor. That one line gives the
/// framework two things: the navigation helpers know which URL proves a click landed,
/// and a test can ask a page whether the browser is really on it, instead of comparing
/// URL strings itself.
/// </summary>
public abstract class BasePage
{
    protected BasePage(IWebDriver driver, string routePath)
    {
        Driver = driver;
        RoutePath = routePath;
        Wait = new WebDriverWait(driver, TimeSpan.FromSeconds(TestConfig.WaitTimeoutSeconds));
    }

    protected IWebDriver Driver { get; }

    protected WebDriverWait Wait { get; }

    /// <summary>The URL fragment that proves the browser is on this page, e.g. "cart.html".</summary>
    public string RoutePath { get; }

    /// <summary>True when the browser's URL is this page's route. Used instead of URL literals in tests.</summary>
    public bool IsCurrentPage => Driver.Url.Contains(RoutePath, StringComparison.OrdinalIgnoreCase);

    protected IWebElement WaitForVisible(By locator) =>
        WaitUntil(
            driver => Find(driver, locator) is { Displayed: true } element ? element : null,
            $"'{locator}' to be visible");

    protected IWebElement WaitForClickable(By locator) =>
        WaitUntil(
            driver => Find(driver, locator) is { Displayed: true, Enabled: true } element ? element : null,
            $"'{locator}' to be clickable");

    /// <summary>
    /// The one polling loop the waits share. A missing element and an element replaced
    /// mid-poll both mean "not ready yet", so both are treated as "ask again".
    /// </summary>
    private IWebElement WaitUntil(Func<IWebDriver, IWebElement?> condition, string description)
    {
        try
        {
            return Wait.Until(condition)!;
        }
        catch (WebDriverTimeoutException)
        {
            throw new WebDriverTimeoutException(
                $"Waited {TestConfig.WaitTimeoutSeconds}s for {description}, but it never happened.");
        }
    }

    private static IWebElement? Find(IWebDriver driver, By locator)
    {
        try
        {
            return driver.FindElement(locator);
        }
        catch (NoSuchElementException)
        {
            return null;
        }
        catch (StaleElementReferenceException)
        {
            return null;
        }
    }

    protected void Click(By locator) => WaitForClickable(locator).Click();

    protected void Type(By locator, string text)
    {
        var element = WaitForVisible(locator);
        element.Clear();
        element.SendKeys(text);
    }

    protected string TextOf(By locator) => WaitForVisible(locator).Text.Trim();

    /// <summary>
    /// Waits for at least one match, then reads every match. The read is retried when a
    /// re-render replaces the nodes between the wait and the read.
    /// </summary>
    protected IReadOnlyList<string> TextsOf(By locator)
    {
        try
        {
            Wait.Until(driver => driver.FindElements(locator).Count > 0);
        }
        catch (WebDriverTimeoutException)
        {
            throw new WebDriverTimeoutException(
                $"Waited {TestConfig.WaitTimeoutSeconds}s for at least one '{locator}' to appear.");
        }

        var attempts = TestConfig.Timeouts.ClickAttempts;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return Driver.FindElements(locator).Select(element => element.Text.Trim()).ToList();
            }
            catch (StaleElementReferenceException) when (attempt < attempts)
            {
                // The list was re-rendered under us; read the fresh one.
            }
        }
    }

    protected bool IsVisible(By locator) => Find(Driver, locator) is { Displayed: true };

    /// <summary>
    /// Clicks something that should navigate, and waits for the expected URL.
    /// The click is retried: this app re-renders the header on every cart change, and a
    /// re-render between the wait and the click replaces the element, which swallows the
    /// click. Each attempt still waits on the real condition (the URL), so a genuine
    /// navigation bug still fails the test.
    /// </summary>
    protected void ClickAndWaitForNavigation(By locator, string urlFragment)
    {
        var attempts = TestConfig.Timeouts.ClickAttempts;
        var perAttempt = TimeSpan.FromSeconds(
            Math.Min(TestConfig.Timeouts.NavigationSeconds, TestConfig.WaitTimeoutSeconds));

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                WaitForClickable(locator).Click();
            }
            catch (StaleElementReferenceException)
            {
                continue;
            }

            try
            {
                new WebDriverWait(Driver, perAttempt)
                    .Until(driver => driver.Url.Contains(urlFragment, StringComparison.OrdinalIgnoreCase));
                return;
            }
            catch (WebDriverTimeoutException) when (attempt < attempts)
            {
                // The click did not navigate; try again on the fresh element.
            }
        }

        throw new WebDriverTimeoutException(
            $"Clicking '{locator}' did not navigate to a URL containing '{urlFragment}' " +
            $"after {attempts} attempts.");
    }

    /// <summary>
    /// Opens a page by its path on the demo app. Used where the app's own client-side
    /// route is unreliable (see the note on the cart in the README).
    /// </summary>
    protected void GoTo(string relativePath) => Driver.Navigate().GoToUrl(TestConfig.Url(relativePath));

    protected void WaitForUrlToContain(string fragment) =>
        Wait.Until(driver => driver.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase));
}
