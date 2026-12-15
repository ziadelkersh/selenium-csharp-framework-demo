using SauceDemo.Tests.TestData;

namespace SauceDemo.Tests.Tests;

[TestFixture]
[Category("Cart")]
public sealed class CartTests : BaseTest
{
    [Test]
    [Description("A product added from the list shows in the header badge and is in the cart.")]
    public void AddingAProduct_ShowsItInTheCart()
    {
        const string product = "Sauce Labs Backpack";

        var inventory = LoginPage
            .EnterUsername(Users.Standard)
            .EnterPassword(Users.Password)
            .Submit()
            .AddToCart(product);

        Assert.That(inventory.CartItemCount, Is.EqualTo(1), "The cart badge should count the added product.");

        var cart = inventory.OpenCart();

        Assert.That(cart.ItemCount, Is.EqualTo(1));
        Assert.That(cart.ItemNames, Is.EquivalentTo(new[] { product }));
    }
}
