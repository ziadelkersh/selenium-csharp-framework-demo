using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.Pages;

/// <summary>
/// Shared behaviour for every page object: the explicit-wait helpers and the
/// few actions that are the same everywhere. No Thread.Sleep anywhere in this
/// project - each helper waits for the actual condition it needs.
/// </summary>
public abstract class BasePage
{
    protected BasePage(IWebDriver driver)
    {
        Driver = driver;
        Wait = new WebDriverWait(driver, TimeSpan.FromSeconds(TestConfig.WaitTimeoutSeconds));
    }

    protected IWebDriver Driver { get; }

    protected WebDriverWait Wait { get; }

    protected IWebElement WaitForVisible(By locator)
    {
        var element = Wait.Until(driver =>
        {
            try
            {
                var candidate = driver.FindElement(locator);
                return candidate.Displayed ? candidate : null;
            }
            catch (NoSuchElementException)
            {
                return null;
            }
            catch (StaleElementReferenceException)
            {
                return null;
            }
        });

        return element ?? throw new WebDriverTimeoutException(
            $"'{locator}' was not visible within {TestConfig.WaitTimeoutSeconds}s.");
    }

    protected IWebElement WaitForClickable(By locator)
    {
        var element = Wait.Until(driver =>
        {
            try
            {
                var candidate = driver.FindElement(locator);
                return candidate.Displayed && candidate.Enabled ? candidate : null;
            }
            catch (NoSuchElementException)
            {
                return null;
            }
            catch (StaleElementReferenceException)
            {
                return null;
            }
        });

        return element ?? throw new WebDriverTimeoutException(
            $"'{locator}' was not clickable within {TestConfig.WaitTimeoutSeconds}s.");
    }

    protected void Click(By locator) => WaitForClickable(locator).Click();

    protected void Type(By locator, string text)
    {
        var element = WaitForVisible(locator);
        element.Clear();
        element.SendKeys(text);
    }

    protected string TextOf(By locator) => WaitForVisible(locator).Text.Trim();

    protected IReadOnlyList<string> TextsOf(By locator)
    {
        Wait.Until(driver =>
        {
            try
            {
                return driver.FindElements(locator).Count > 0;
            }
            catch (StaleElementReferenceException)
            {
                return false;
            }
        });

        return Driver.FindElements(locator).Select(element => element.Text.Trim()).ToList();
    }

    protected bool IsVisible(By locator)
    {
        try
        {
            return Driver.FindElement(locator).Displayed;
        }
        catch (NoSuchElementException)
        {
            return false;
        }
        catch (StaleElementReferenceException)
        {
            return false;
        }
    }


    /// <summary>
    /// Clicks something that should navigate, and waits for the expected URL.
    /// The click is retried a few times: this app re-renders the header on every
    /// cart change, and a re-render between the wait and the click replaces the
    /// element, which swallows the click. Each attempt still waits on the real
    /// condition (the URL), so a genuine navigation bug still fails the test.
    /// </summary>
    protected void ClickAndWaitForNavigation(By locator, string urlFragment)
    {
        const int attempts = 3;
        var perAttemptTimeout = TimeSpan.FromSeconds(Math.Min(3, TestConfig.WaitTimeoutSeconds));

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
                new WebDriverWait(Driver, perAttemptTimeout)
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
    /// Opens a page by its path on the demo app. Used where the app's own
    /// client-side route is unreliable (see the note on the cart in the README).
    /// </summary>
    protected void GoTo(string relativePath)
    {
        Driver.Navigate().GoToUrl(new Uri(new Uri(TestConfig.BaseUrl), relativePath));
    }

    protected void WaitForUrlToContain(string fragment) =>
        Wait.Until(driver => driver.Url.Contains(fragment, StringComparison.OrdinalIgnoreCase));
}
