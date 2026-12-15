using OpenQA.Selenium;

namespace SauceDemo.Tests.Pages;

public sealed class CartPage : BasePage
{
    public const string Path = "cart.html";

    private static readonly By CartItems = By.CssSelector(".cart_item");
    private static readonly By CartItemNames = By.CssSelector(".inventory_item_name");
    private static readonly By CheckoutButton = By.Id("checkout");
    private static readonly By ContinueShoppingButton = By.Id("continue-shopping");

    public CartPage(IWebDriver driver) : base(driver, Path)
    {
    }

    public IReadOnlyList<string> ItemNames => TextsOf(CartItemNames);

    public int ItemCount => Driver.FindElements(CartItems).Count;

    public CheckoutStepOnePage Checkout()
    {
        ClickAndWaitForNavigation(CheckoutButton, CheckoutStepOnePage.Path);
        return new CheckoutStepOnePage(Driver);
    }

    public InventoryPage ContinueShopping()
    {
        ClickAndWaitForNavigation(ContinueShoppingButton, InventoryPage.Path);
        return new InventoryPage(Driver);
    }
}
