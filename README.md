# Selenium C# UI Test Framework (demo)

A small UI test framework for [Sauce Demo](https://www.saucedemo.com), the public
sample storefront used for practicing test automation. The application is not
mine and I did not write it. Everything in this repository is.

The point of the project is to show how I structure a Selenium suite: page
objects, a driver factory, explicit waits, and a CI pipeline that runs the tests
on every push.

Five tests run against the live public site and pass.

## Stack

| Piece | Choice | Version |
| --- | --- | --- |
| Runtime | .NET | 8 |
| Browser automation | Selenium WebDriver | 4.55 |
| Test framework | NUnit | 3.14 |
| Test runner | NUnit3TestAdapter + Microsoft.NET.Test.Sdk | 4.5 / 17.12 |
| CI | GitHub Actions | - |

There are no driver binaries in the repository. Selenium 4 ships Selenium
Manager, which resolves and downloads the matching driver at run time.

## Project structure

```
selenium-csharp-framework-demo/
├── .github/workflows/ci.yml           # restore, build, run tests, upload results
├── tests/SauceDemo.Tests/
│   ├── Config/TestConfig.cs           # run settings, environment-variable driven
│   ├── Drivers/DriverFactory.cs       # builds Chrome or Firefox, headless or not
│   ├── Pages/BasePage.cs              # wait helpers shared by every page
│   ├── Pages/LoginPage.cs
│   ├── Pages/InventoryPage.cs
│   ├── Pages/CartPage.cs
│   ├── Pages/CheckoutStepOnePage.cs   # customer information form
│   ├── Pages/CheckoutStepTwoPage.cs   # order overview
│   ├── Pages/CheckoutCompletePage.cs
│   ├── TestData/Users.cs              # the demo accounts Sauce Demo publishes
│   └── Tests/
│       ├── BaseTest.cs                # fresh browser per test, screenshot on failure
│       ├── LoginTests.cs
│       ├── CartTests.cs
│       ├── SortingTests.cs
│       └── CheckoutTests.cs
└── SeleniumCSharpFrameworkDemo.sln
```

## Why page objects

The tests read as user journeys and the selectors live in one place per page. When
Sauce Demo changes a button's id, the fix is in one page class rather than in
every test that touches that button.

Navigation returns the next page object (`LoginPage.Submit()` returns an
`InventoryPage`), so a test cannot call a cart method before it has reached the
cart, and the compiler catches the mistake instead of the test failing at run
time.

Each page object exposes intent, not elements: `AddToCart("Sauce Labs Backpack")`
rather than a sequence of clicks on CSS selectors. The tests never touch a
`By` locator.

## Why NUnit

- `[SetUp]` and `[TearDown]` give each test a clean browser session without
  shared state, which is what keeps UI tests independent.
- `[TestCase]` and `[Category]` make it cheap to data-drive a test or to run a
  subset (`dotnet test --filter TestCategory=Checkout`).
- The assertion model is readable and its failure messages are specific
  (`Is.Ordered.Ascending`, `Does.Contain(...).IgnoreCase`).
- It is the framework most C# teams I have worked with already run, and it has
  first-class support from the standard `dotnet test` runner.

## How waits are handled

There is no `Thread.Sleep` anywhere in this project.

- Every page object inherits `BasePage`, which owns a `WebDriverWait` configured
  from `WAIT_TIMEOUT_SECONDS` (default 10).
- `WaitForVisible` and `WaitForClickable` poll until the element is actually
  displayed and enabled, and treat `NoSuchElementException` and
  `StaleElementReferenceException` as "not ready yet" rather than as failures.
  A timeout throws with the locator and the timeout in the message, so a CI
  failure says which element never appeared.
- The implicit wait is set to `0` on purpose. A non-zero implicit wait silently
  adds its duration to every single `FindElement`, which makes slow tests look
  fast and hides real timing problems.
- Assertions on changing state wait for the state, not for a fixed delay: for
  example, `AddToCart` waits for the cart badge to count the new product before
  the test reads it, and navigation waits for the URL fragment of the next page.
- Clicks that navigate go through `ClickAndWaitForNavigation`, which waits for the
  URL and retries a swallowed click on a fresh element. Reads retry across
  `StaleElementReferenceException`, because this app re-renders the header on
  every cart change and the node the test just found can be replaced underneath
  it.

## Tests

| Test | What it covers |
| --- | --- |
| `ValidUser_ReachesProductList` | Happy-path login lands on the product list |
| `LockedOutUser_IsRejected` | Negative login: a locked-out account sees the error and stays on the login page |
| `AddingTwoProducts_ShowsBothInTheCart` | Add two products, badge shows 2, both products are in the cart |
| `StandardUser_CanCompleteACheckout` | End to end: add to cart, checkout, fill the form, finish, confirmation |
| `SortByPriceLowToHigh_ListsPricesAscending` | Sorting by price low to high actually orders the prices |

The accounts used are the ones Sauce Demo publishes on its own login page
(`standard_user` / `locked_out_user`, password `secret_sauce`). They are public
demo credentials, not secrets. Nothing in this repository is a credential for a
real system.

## Running it locally

Requirements: .NET 8 SDK and Chrome (or Firefox).

```bash
git clone https://github.com/ziadelkersh/selenium-csharp-framework-demo.git
cd selenium-csharp-framework-demo
dotnet test
```

That runs all five tests headless. To watch the browser:

```bash
HEADLESS=false dotnet test
```

Other settings:

```bash
BROWSER=firefox dotnet test          # Firefox instead of Chrome
BASE_URL=https://www.saucedemo.com dotnet test
WAIT_TIMEOUT_SECONDS=20 dotnet test  # slower machine or slow network
dotnet test --filter TestCategory=Checkout
```

A failed test saves a screenshot to the test working directory under
`screenshots/` and attaches it to the test result.

## Continuous integration

`.github/workflows/ci.yml` runs on every push to `main`, on every pull request
and on demand:

1. restore, build in Release
2. run the suite headless on Chrome (preinstalled on the runner)
3. upload `TestResults/` (the `.trx` file) and any failure screenshots as a
   build artefact, even when the run fails

## A note on the demo app

Sauce Demo's cart icon in the header is a client-side route that intermittently
ignores real mouse clicks in headless Chrome. I measured it directly: in some
browser sessions the click does nothing no matter how many times it is retried,
while the same click navigates normally in others. It is a bug in the demo app,
not in the test code.

Rather than make every cart test depend on that one control, the suite fills the
cart through the UI (real clicks on "Add to cart") and then opens the cart page by
URL. Everything inside the cart, the checkout form and the confirmation page is
driven through the UI. The alternative, a silent retry loop that eventually gives
up, would have made the suite red at random for a reason that has nothing to do
with the code being tested.

## What I would add next

- Parallel execution across fixtures, with a browser per fixture, to keep the
  suite fast as it grows.
- A `testsettings.json` instead of environment variables, so a run can be
  configured without exporting anything.
- A browser matrix in CI (Chrome and Firefox jobs) once there is more than one
  suite worth running twice.
- A retry wrapper for the network-dependent steps, kept deliberately small and
  logged, so genuine flakiness is visible instead of hidden.
- An API call to reset or seed state where the application supports it, which
  removes the UI setup steps from the longer journeys.
- Richer reporting (Allure or an HTML report) if the suite is ever run by people
  who will not read a `.trx` file.
