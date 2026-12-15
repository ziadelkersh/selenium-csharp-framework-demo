using SauceDemo.Tests.TestData;

namespace SauceDemo.Tests.Tests;

[TestFixture]
[Category("Sorting")]
public sealed class SortingTests : BaseTest
{
    [Test]
    [Description("Sorting by price low to high orders the prices ascending on the page itself.")]
    public void SortByPriceLowToHigh_ListsPricesAscending()
    {
        var inventory = LoginPage
            .EnterUsername(Users.Standard)
            .EnterPassword(Users.Password)
            .Submit()
            .SortBy("Price (low to high)");

        var prices = inventory.ProductPricesAsNumbers;

        Assert.That(prices, Is.Not.Empty);
        Assert.That(prices, Is.Ordered.Ascending,
            $"Prices should be ascending but were: {string.Join(", ", inventory.ProductPrices)}");
    }
}
