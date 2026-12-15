using NUnit.Framework.Interfaces;
using OpenQA.Selenium;
using SauceDemo.Tests.Config;
using SauceDemo.Tests.Drivers;
using SauceDemo.Tests.Pages;

namespace SauceDemo.Tests.Tests;

/// <summary>
/// One browser per test. Each test gets a fresh session and starts on the login
/// page, so tests do not depend on each other or on their running order.
/// </summary>
public abstract class BaseTest
{
    protected IWebDriver Driver = null!;

    protected LoginPage LoginPage = null!;

    [SetUp]
    public void SetUp()
    {
        Driver = DriverFactory.Create();

        // Explicit waits only: an implicit wait would quietly change how long every
        // FindElement takes and hide the real timing of the page.
        Driver.Manage().Timeouts().ImplicitWait = TimeSpan.Zero;
        Driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(TestConfig.Timeouts.PageLoadSeconds);

        LoginPage = new LoginPage(Driver).Open();
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            if (TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed)
            {
                CaptureScreenshot(TestContext.CurrentContext.Test.Name);
            }
        }
        finally
        {
            Driver.Quit();
            Driver.Dispose();
        }
    }

    private void CaptureScreenshot(string testName)
    {
        try
        {
            var directory = Path.Combine(TestContext.CurrentContext.WorkDirectory, "screenshots");
            Directory.CreateDirectory(directory);

            var safeName = string.Concat(testName.Split(Path.GetInvalidFileNameChars()));
            var path = Path.Combine(directory, $"{safeName}-{DateTime.Now:yyyyMMdd-HHmmss}.png");

            ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(path);
            TestContext.AddTestAttachment(path, "Screenshot at failure");
        }
        catch (Exception exception)
        {
            // A screenshot must never turn a test failure into a different failure.
            TestContext.Out.WriteLine($"Could not capture screenshot: {exception.Message}");
        }
    }
}
