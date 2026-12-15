using OpenQA.Selenium;

namespace SauceDemo.Tests.Pages;

/// <summary>The order overview: totals on the left, Finish on the right.</summary>
public sealed class CheckoutStepTwoPage : BasePage
{
    public const string Path = "checkout-step-two.html";

    private static readonly By SummaryItemNames = By.CssSelector(".inventory_item_name");
    private static readonly By ItemTotal = By.CssSelector(".summary_subtotal_label");
    private static readonly By TaxLabel = By.CssSelector(".summary_tax_label");
    private static readonly By GrandTotal = By.CssSelector(".summary_total_label");
    private static readonly By FinishButton = By.Id("finish");

    public CheckoutStepTwoPage(IWebDriver driver) : base(driver, Path)
    {
    }

    public IReadOnlyList<string> ItemNames => TextsOf(SummaryItemNames);

    public string ItemTotalText => TextOf(ItemTotal);

    public string TaxText => TextOf(TaxLabel);

    public string GrandTotalText => TextOf(GrandTotal);

    public CheckoutCompletePage Finish()
    {
        ClickAndWaitForNavigation(FinishButton, CheckoutCompletePage.Path);
        return new CheckoutCompletePage(Driver);
    }
}
