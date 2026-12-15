# Selenium C# UI Test Framework (demo)

A small UI test framework for [Sauce Demo](https://www.saucedemo.com), the public
sample storefront used for practicing test automation. The application is not
mine and I did not write it. Everything in this repository is.

The point of the project is to show how I structure a Selenium suite: page
objects, a driver factory, explicit waits, and a CI pipeline that runs the tests
on every push. It doubles as my own reference for how a framework like this should
look, which is why the walkthrough below is written for me rather than for a
reviewer.

Five tests run against the live public site and pass.


## How this project fits together

This section is the walkthrough I want when I come back to this repo in six months.

### The short version

A test opens a browser, does what a person would do on the site, and checks what
happened. Every other folder exists so that sentence stays readable when the
suite has two hundred tests instead of five.

### The layers, from the outside in

| Folder | What lives there | Why it exists |
| --- | --- | --- |
| `Tests/` | The tests themselves | Each file is one area of the product: login, cart, sorting, checkout. Each test method is one journey a user could take. |
| `Tests/BaseTest.cs` | Setup and teardown shared by every test | A fresh browser per test, the login page opened, and a screenshot saved if the test fails. No test depends on another one having run first. |
| `Pages/` | One class per screen | The selectors and the actions of a screen live here, in one place. When a button's id changes, I fix one file, not forty tests. |
| `Pages/BasePage.cs` | The behaviour every page shares | Waits, click, type, read text. Written once so no test and no page object has to invent its own timing. |
| `Drivers/DriverFactory.cs` | Builds the browser | Chrome or Firefox, headless or not, read from configuration. One place to change if the CI environment changes. |
| `testsettings.json` | Every value a run reads | Base URL, browser, headless, the five timeouts, the demo accounts, the checkout details. One file to edit for a local run. |
| `Config/TestConfig.cs` | Reads that file | The only class that opens a file or an environment variable. Environment variables override the file, so CI configures a run without touching the repo. |
| `TestData/` | Names for the accounts and products | `Users.Standard` and `Products.Backpack` read from the config. A test reads a name, not a string, and the values stay in one file. |

The dependency direction only goes one way: tests know about pages, pages know
about `BasePage`, and nothing knows about the tests. That is what keeps a change
in the app from rippling through everything.

### What happens in one test, step by step

Take `CheckoutTests.StandardUser_CanCompleteACheckout`:

1. `BaseTest.SetUp` asks `DriverFactory` for a browser, sets the implicit wait to
   zero, and opens the login page.
2. `LoginPage.EnterUsername(...).EnterPassword(...).Submit()` fills the form and
   clicks Sign in. `Submit` waits for the URL to reach `inventory.html` before it
   returns, and it returns an `InventoryPage`, so the next call cannot be made
   before the page is there.
3. `InventoryPage.AddToCart("Sauce Labs Bolt T-Shirt")` finds that product's card,
   clicks its button, and waits for the cart badge to count it.
4. `OpenCart()` opens the cart page and `Checkout()` moves to the customer form.
5. `CheckoutStepOnePage.FillCustomerDetails(...).Continue()` fills the form and
   waits for the order overview.
6. The test asserts on the overview: the product is listed, the item total and the
   grand total are there.
7. `Finish()` waits for the confirmation page, and the test asserts on the header
   text and the URL.
8. `BaseTest.TearDown` closes the browser. If anything failed, it saves a
   screenshot next to the test results first.

### Adding a test

1. If the screen is new, add a page class with its selectors as `private static
   readonly By` fields and its route as a `Path` constant, and expose actions
   (`Login()`, `AddToCart(name)`) rather than elements.
2. If it navigates, make the method wait for the next page's `Path` and return that
   page object.
3. Write the test as a chain of those actions, then assert.
4. Run it locally with `dotnet test --filter FullyQualifiedName~MyTest`.

`NOTES.md` has the same three recipes written out in more detail, including where a
new config value goes.

### Reading a failure

- The assertion message says what was expected and what the page actually showed.
- A timeout message names the locator and the timeout, so it tells me which element
  never appeared rather than just "test failed".
- A failed test leaves a PNG in `screenshots/` under the test working directory,
  and the CI run keeps it as an artefact.
- In CI, the `.trx` file in `TestResults/` has the full stack trace per test.

## How the CI workflow works

`.github/workflows/ci.yml` runs on every push to `main`, on every pull request and
on demand from the Actions tab:

1. checks out the code and installs the .NET 8 SDK
2. `dotnet restore`, then `dotnet build -c Release`
3. `dotnet test -c Release` with `HEADLESS=true` and `BROWSER=chrome`. The runner
   already has Chrome; Selenium Manager downloads the matching driver the first
   time a test runs.
4. uploads `TestResults/` and any failure screenshots as an artefact, even when
   the run fails, and keeps it for 14 days

A green tick on a pull request therefore means the suite ran against the live site
and passed, not just that the code compiled.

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
│   ├── testsettings.json              # every value a run reads (the config seam)
│   ├── Config/TestConfig.cs           # reads it; environment variables win
│   ├── Drivers/DriverFactory.cs       # builds Chrome or Firefox, headless or not
│   ├── Pages/BasePage.cs              # wait helpers shared by every page
│   ├── Pages/LoginPage.cs
│   ├── Pages/InventoryPage.cs
│   ├── Pages/CartPage.cs
│   ├── Pages/CheckoutStepOnePage.cs   # customer information form
│   ├── Pages/CheckoutStepTwoPage.cs   # order overview
│   ├── Pages/CheckoutCompletePage.cs
│   ├── Pages/SortOrder.cs             # the sort options, as an enum
│   ├── TestData/Users.cs              # names for the accounts in testsettings.json
│   ├── TestData/Products.cs           # the products the tests pick
│   └── Tests/
│       ├── BaseTest.cs                # fresh browser per test, screenshot on failure
│       ├── LoginTests.cs
│       ├── CartTests.cs
│       ├── SortingTests.cs
│       └── CheckoutTests.cs
└── SeleniumCSharpFrameworkDemo.sln
```

Every page class declares its route once (`public const string Path = "cart.html";`),
which is what the navigation helpers wait on and what `IsCurrentPage` compares. No
test and no page builds a URL from a string.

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
| `AddingAProduct_ShowsItInTheCart` | Add a product, the badge counts it, and it is in the cart |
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

Other settings, as environment variables that override `testsettings.json`:

```bash
BROWSER=firefox dotnet test          # Firefox instead of Chrome
BASE_URL=https://www.saucedemo.com dotnet test
WAIT_TIMEOUT_SECONDS=20 dotnet test  # slower machine or slow network
dotnet test --filter TestCategory=Checkout
```

For a lasting local change, edit `tests/SauceDemo.Tests/testsettings.json` instead:
base URL, browser, headless, the five timeouts, the demo accounts and the checkout
details are all there, each with a comment. `TEST_SETTINGS_FILE` points a run at a
different file.

A failed test saves a screenshot to the test working directory under
`screenshots/` and attaches it to the test result.

## A note on the demo app

Sauce Demo's controls are React elements that sometimes ignore a real mouse click
in headless Chrome, even when the element is visible, enabled and the topmost
element at that point. I measured it directly:

- The header cart icon is a client-side route that does nothing at all in some
  browser sessions, however many times it is clicked.
- On "Add to cart", the first click in a session works and later ones are ignored:
  the button stays "Add to cart", the badge does not change, and a JavaScript
  click on the same element does work.

Both are bugs in the demo app, not in the test code. The suite is written so they
cannot make it red at random, without hiding them:

- The cart is opened by URL after the cart is filled through the UI, instead of
  through the header icon.
- Each cart test adds one product, then checks the badge and the cart contents. It
  does not chain a second add.
- `AddToCart` clicks for real first, and only falls back to a script click if the
  app ignored it. The failure log and the measurements are in `LOG.md`.

Everything inside the cart, the checkout form and the confirmation page is still
driven through the UI, with real clicks and real typing.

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
