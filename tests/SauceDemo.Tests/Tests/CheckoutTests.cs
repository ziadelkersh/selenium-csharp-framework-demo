using SauceDemo.Tests.Config;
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
        var overview = LoginPage
            .SignIn(Users.Standard)
            .AddToCart(Products.BoltTShirt)
            .OpenCart()
            .Checkout()
            .FillCustomerDetails(TestConfig.Customer)
            .Continue();

        Assert.That(overview.ItemNames, Does.Contain(Products.BoltTShirt));
        Assert.That(overview.ItemTotalText, Does.StartWith("Item total:").And.Contain("$"));
        Assert.That(overview.GrandTotalText, Does.StartWith("Total:").And.Contain("$"));

        var confirmation = overview.Finish();

        Assert.That(confirmation.ConfirmationHeader, Is.EqualTo("Thank you for your order!"));
        Assert.That(confirmation.ConfirmationText, Does.Contain("dispatched"));
        Assert.That(confirmation.IsCurrentPage, Is.True, "The browser should be on the confirmation page.");
    }
}
