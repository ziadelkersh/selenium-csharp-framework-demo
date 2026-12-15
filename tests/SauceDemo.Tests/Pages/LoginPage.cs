using OpenQA.Selenium;
using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.Pages;

/// <summary>The sign-in screen, which is also the site's landing page.</summary>
public sealed class LoginPage : BasePage
{
    /// <summary>The login page is the site root, so its route is the base URL itself.</summary>
    public const string Path = "/";

    private static readonly By UsernameField = By.Id("user-name");
    private static readonly By PasswordField = By.Id("password");
    private static readonly By LoginButton = By.Id("login-button");
    private static readonly By ErrorMessage = By.CssSelector("[data-test='error']");

    public LoginPage(IWebDriver driver) : base(driver, Path)
    {
    }

    public LoginPage Open()
    {
        Driver.Navigate().GoToUrl(TestConfig.BaseUrl);
        WaitForVisible(LoginButton);
        return this;
    }

    public LoginPage EnterUsername(string username)
    {
        Type(UsernameField, username);
        return this;
    }

    public LoginPage EnterPassword(string password)
    {
        Type(PasswordField, password);
        return this;
    }

    /// <summary>Fills the form from an account in testsettings.json, without submitting.</summary>
    public LoginPage EnterCredentials(UserAccount account) => EnterUsername(account.Username).EnterPassword(account.Password);

    /// <summary>The whole happy-path login, for the tests that are not about the form itself.</summary>
    public InventoryPage SignIn(UserAccount account) => EnterCredentials(account).Submit();

    /// <summary>Submits the form and returns the page a valid login lands on.</summary>
    public InventoryPage Submit()
    {
        ClickAndWaitForNavigation(LoginButton, InventoryPage.Path);
        return new InventoryPage(Driver);
    }

    /// <summary>Submits the form expecting it to be rejected, and returns this page.</summary>
    public LoginPage SubmitExpectingFailure()
    {
        Click(LoginButton);
        WaitForVisible(ErrorMessage);
        return this;
    }

    /// <summary>A login that must fail, from an account in testsettings.json.</summary>
    public LoginPage SignInExpectingFailure(UserAccount account) => EnterCredentials(account).SubmitExpectingFailure();

    public string ErrorMessageText => TextOf(ErrorMessage);

    public bool IsErrorDisplayed => IsVisible(ErrorMessage);
}
