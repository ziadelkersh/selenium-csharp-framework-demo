using OpenQA.Selenium;

namespace SauceDemo.Tests.Pages;

/// <summary>The customer information form.</summary>
public sealed class CheckoutStepOnePage : BasePage
{
    private static readonly By FirstNameField = By.Id("first-name");
    private static readonly By LastNameField = By.Id("last-name");
    private static readonly By PostalCodeField = By.Id("postal-code");
    private static readonly By ContinueButton = By.Id("continue");
    private static readonly By ErrorMessage = By.CssSelector("[data-test='error']");

    public CheckoutStepOnePage(IWebDriver driver) : base(driver)
    {
    }

    public CheckoutStepOnePage FillCustomerDetails(string firstName, string lastName, string postalCode)
    {
        Type(FirstNameField, firstName);
        Type(LastNameField, lastName);
        Type(PostalCodeField, postalCode);
        return this;
    }

    public CheckoutStepTwoPage Continue()
    {
        ClickAndWaitForNavigation(ContinueButton, "checkout-step-two.html");
        return new CheckoutStepTwoPage(Driver);
    }

    public string ErrorMessageText => TextOf(ErrorMessage);
}
