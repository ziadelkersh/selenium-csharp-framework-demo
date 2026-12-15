using SauceDemo.Tests.Pages;
using SauceDemo.Tests.TestData;

namespace SauceDemo.Tests.Tests;

[TestFixture]
[Category("Login")]
public sealed class LoginTests : BaseTest
{
    [Test]
    [Description("A valid published test account reaches the product list.")]
    public void ValidUser_ReachesProductList()
    {
        var inventory = LoginPage.SignIn(Users.Standard);

        Assert.That(inventory.Title, Is.EqualTo("Products"));
        Assert.That(inventory.IsLoaded, Is.True, "The product list should be visible after login.");
        Assert.That(inventory.ProductNames, Is.Not.Empty);
    }

    [Test]
    [Description("A locked-out account is rejected and stays on the login page.")]
    public void LockedOutUser_IsRejected()
    {
        var stillOnLoginPage = LoginPage.SignInExpectingFailure(Users.LockedOut);

        Assert.That(stillOnLoginPage.ErrorMessageText, Does.Contain("locked out").IgnoreCase);
        Assert.That(stillOnLoginPage.IsErrorDisplayed, Is.True);
        Assert.That(Driver.Url, Does.Not.Contain(InventoryPage.Path),
            "A rejected login must not reach the product list.");
    }
}
