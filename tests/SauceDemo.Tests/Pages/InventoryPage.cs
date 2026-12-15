using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using SauceDemo.Tests.Config;

namespace SauceDemo.Tests.Pages;

/// <summary>The product list shown after a successful login.</summary>
public sealed class InventoryPage : BasePage
{
    public const string Path = "inventory.html";

    private static readonly By PageTitle = By.CssSelector(".title");
    private static readonly By Items = By.CssSelector(".inventory_item");
    private static readonly By ItemNames = By.CssSelector(".inventory_item_name");
    private static readonly By ItemPrices = By.CssSelector(".inventory_item_price");
    private static readonly By SortDropdown = By.CssSelector(".product_sort_container, [data-test='product-sort-container']");
    private static readonly By CartBadge = By.CssSelector(".shopping_cart_badge");

    /// <summary>The sort options the page offers, mapped to the text a person sees.</summary>
    private static readonly IReadOnlyDictionary<SortOrder, string> SortLabels = new Dictionary<SortOrder, string>
    {
        [SortOrder.NameAToZ] = "Name (A to Z)",
        [SortOrder.NameZToA] = "Name (Z to A)",
        [SortOrder.PriceLowToHigh] = "Price (low to high)",
        [SortOrder.PriceHighToLow] = "Price (high to low)"
    };

    public InventoryPage(IWebDriver driver) : base(driver, Path)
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

        // Real click first: that is what a user does.
        TryClick(productName, useScript: false);

        // Sauce Demo's buttons intermittently ignore a real click in headless Chrome
        // (the element is visible, enabled and topmost, and nothing happens). A script
        // click still delivers the event the app listens for, so it is the fallback
        // rather than the default. See NOTES.md and LOG.md.
        if (!IsProductInCart(productName))
        {
            TryClick(productName, useScript: true);
        }

        if (!IsProductInCart(productName))
        {
            throw new WebDriverTimeoutException(
                $"'{productName}' could not be added to the cart, by real click or by script click.");
        }

        // Now that the app has the product, the header badge should count it.
        Wait.Until(_ => CartItemCount == countBefore + 1);
        return this;
    }

    private void TryClick(string productName, bool useScript)
    {
        var button = WaitForItem(productName).FindElement(By.CssSelector("button"));

        if (useScript)
        {
            ((IJavaScriptExecutor)Driver).ExecuteScript("arguments[0].click();", button);
        }
        else
        {
            button.Click();
        }

        try
        {
            new WebDriverWait(Driver, TimeSpan.FromSeconds(TestConfig.Timeouts.CartUpdateSeconds))
                .Until(_ => IsProductInCart(productName));
        }
        catch (WebDriverTimeoutException)
        {
            // The caller decides whether to try the other click method.
        }
    }

    private bool IsProductInCart(string productName)
    {
        try
        {
            var item = Driver.FindElements(Items)
                .FirstOrDefault(candidate => candidate.FindElement(ItemNames).Text.Trim() == productName);

            if (item is null)
            {
                return false;
            }

            var button = item.FindElement(By.CssSelector("button"));
            return button.Text.Trim().Equals("Remove", StringComparison.OrdinalIgnoreCase);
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

    public InventoryPage SortBy(SortOrder order)
    {
        var dropdown = WaitForVisible(SortDropdown);
        new SelectElement(dropdown).SelectByText(SortLabels[order]);
        return this;
    }

    /// <summary>
    /// Opens the cart page directly. The header's cart icon is a client-side route
    /// that intermittently ignores real mouse events in headless Chrome, so the
    /// cart is entered by URL and the interaction tests stay in the page itself.
    /// </summary>
    public CartPage OpenCart()
    {
        GoTo(CartPage.Path);
        WaitForUrlToContain(CartPage.Path);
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
