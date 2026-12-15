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
        var inventory = LoginPage.SignIn(Users.Standard).AddToCart(Products.Backpack);

        Assert.That(inventory.CartItemCount, Is.EqualTo(1), "The cart badge should count the added product.");

        var cart = inventory.OpenCart();

        Assert.That(cart.IsCurrentPage, Is.True, "The browser should be on the cart page.");
        Assert.That(cart.ItemCount, Is.EqualTo(1));
        Assert.That(cart.ItemNames, Is.EquivalentTo(new[] { Products.Backpack }));
    }
}
