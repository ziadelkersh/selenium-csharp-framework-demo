using SauceDemo.Tests.TestData;

namespace SauceDemo.Tests.Tests;

[TestFixture]
[Category("Cart")]
public sealed class CartTests : BaseTest
{
    [Test]
    [Description("Two products added from the list both appear in the cart and the badge counts them.")]
    public void AddingTwoProducts_ShowsBothInTheCart()
    {
        const string firstProduct = "Sauce Labs Backpack";
        const string secondProduct = "Sauce Labs Bike Light";

        var inventory = LoginPage
            .EnterUsername(Users.Standard)
            .EnterPassword(Users.Password)
            .Submit()
            .AddToCart(firstProduct)
            .AddToCart(secondProduct);

        Assert.That(inventory.CartItemCount, Is.EqualTo(2), "The cart badge should show two items.");

        var cart = inventory.OpenCart();

        Assert.That(cart.ItemCount, Is.EqualTo(2));
        Assert.That(cart.ItemNames, Does.Contain(firstProduct));
        Assert.That(cart.ItemNames, Does.Contain(secondProduct));
    }
}
