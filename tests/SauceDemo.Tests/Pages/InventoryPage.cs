using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace SauceDemo.Tests.Pages;

/// <summary>The product list shown after a successful login.</summary>
public sealed class InventoryPage : BasePage
{
    private static readonly By PageTitle = By.CssSelector(".title");
    private static readonly By Items = By.CssSelector(".inventory_item");
    private static readonly By ItemNames = By.CssSelector(".inventory_item_name");
    private static readonly By ItemPrices = By.CssSelector(".inventory_item_price");
    private static readonly By SortDropdown = By.CssSelector(".product_sort_container, [data-test='product-sort-container']");
    private static readonly By CartBadge = By.CssSelector(".shopping_cart_badge");

    public InventoryPage(IWebDriver driver) : base(driver)
    {
    }

    public string Title => TextOf(PageTitle);

    public bool IsLoaded => IsVisible(Items);

    public IReadOnlyList<string> ProductNames => TextsOf(ItemNames);

    /// <summary>Prices as the page shows them, e.g. "$29.99".</summary>
    public IReadOnlyList<string> ProductPrices => TextsOf(ItemPrices);

    public IReadOnlyList<decimal> ProductPricesAsNumbers =>
        ProductPrices.Select(ParsePrice).ToList();

    public int CartItemCount => IsVisible(CartBadge) ? int.Parse(TextOf(CartBadge)) : 0;

    public InventoryPage AddToCart(string productName)
    {
        var countBefore = CartItemCount;

        WaitForItem(productName).FindElement(By.CssSelector("button")).Click();

        // Wait for the badge to actually count this product, so the caller can
        // assert on the badge without racing the app's re-render.
        Wait.Until(_ => CartItemCount == countBefore + 1);
        return this;
    }

    public InventoryPage SortBy(string visibleOption)
    {
        var dropdown = WaitForVisible(SortDropdown);
        new SelectElement(dropdown).SelectByText(visibleOption);
        return this;
    }

    /// <summary>
    /// Opens the cart page directly. The header's cart icon is a client-side route
    /// that intermittently ignores real mouse events in headless Chrome, so the
    /// cart is entered by URL and the interaction tests stay in the page itself.
    /// </summary>
    public CartPage OpenCart()
    {
        GoTo("cart.html");
        WaitForUrlToContain("cart.html");
        return new CartPage(Driver);
    }

    private IWebElement WaitForItem(string productName)
    {
        var item = Wait.Until(driver =>
        {
            foreach (var candidate in driver.FindElements(Items))
            {
                try
                {
                    if (candidate.FindElement(ItemNames).Text.Trim() == productName)
                    {
                        return candidate;
                    }
                }
                catch (StaleElementReferenceException)
                {
                    // Re-render in progress; the next poll sees fresh elements.
                }
            }

            return null;
        });

        return item ?? throw new WebDriverTimeoutException(
            $"Product '{productName}' was not found on the product list.");
    }

    private static decimal ParsePrice(string price) =>
        decimal.Parse(price.Replace("$", string.Empty).Trim(), System.Globalization.CultureInfo.InvariantCulture);
}
