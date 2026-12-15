using OpenQA.Selenium;
using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.Pages;

public sealed class LoginPage : BasePage
{
    private static readonly By UsernameField = By.Id("user-name");
    private static readonly By PasswordField = By.Id("password");
    private static readonly By LoginButton = By.Id("login-button");
    private static readonly By ErrorMessage = By.CssSelector("[data-test='error']");

    public LoginPage(IWebDriver driver) : base(driver)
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

    /// <summary>Submits the form and returns the page a valid login lands on.</summary>
    public InventoryPage Submit()
    {
        ClickAndWaitForNavigation(LoginButton, "inventory.html");
        return new InventoryPage(Driver);
    }

    /// <summary>Submits the form expecting it to be rejected, and returns this page.</summary>
    public LoginPage SubmitExpectingFailure()
    {
        Click(LoginButton);
        WaitForVisible(ErrorMessage);
        return this;
    }

    public string ErrorMessageText => TextOf(ErrorMessage);

    public bool IsErrorDisplayed => IsVisible(ErrorMessage);
}
