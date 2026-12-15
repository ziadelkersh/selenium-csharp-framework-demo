using OpenQA.Selenium;

namespace SauceDemo.Tests.Pages;

public sealed class CheckoutCompletePage : BasePage
{
    private static readonly By HeaderLocator = By.CssSelector(".complete-header");
    private static readonly By TextLocator = By.CssSelector(".complete-text");

    public CheckoutCompletePage(IWebDriver driver) : base(driver)
    {
    }

    public string ConfirmationHeader => TextOf(HeaderLocator);

    public string ConfirmationText => TextOf(TextLocator);
}
