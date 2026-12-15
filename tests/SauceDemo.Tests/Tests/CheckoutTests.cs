using SauceDemo.Tests.TestData;

namespace SauceDemo.Tests.Tests;

[TestFixture]
[Category("Checkout")]
public sealed class CheckoutTests : BaseTest
{
    [Test]
    [Description("End to end: add a product, complete the checkout form, finish, see the confirmation.")]
    public void StandardUser_CanCompleteACheckout()
    {
        const string product = "Sauce Labs Bolt T-Shirt";

        var overview = LoginPage
            .EnterUsername(Users.Standard)
            .EnterPassword(Users.Password)
            .Submit()
            .AddToCart(product)
            .OpenCart()
            .Checkout()
            .FillCustomerDetails("Ziad", "Tester", "21611")
            .Continue();

        Assert.That(overview.ItemNames, Does.Contain(product));
        Assert.That(overview.ItemTotalText, Does.StartWith("Item total:").And.Contain("$"));
        Assert.That(overview.GrandTotalText, Does.StartWith("Total:").And.Contain("$"));

        var confirmation = overview.Finish();

        Assert.That(confirmation.ConfirmationHeader, Is.EqualTo("Thank you for your order!"));
        Assert.That(confirmation.ConfirmationText, Does.Contain("dispatched"));
        Assert.That(Driver.Url, Does.Contain("checkout-complete.html"));
    }
}
