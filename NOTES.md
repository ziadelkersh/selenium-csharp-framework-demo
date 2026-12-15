# Notes to myself: how this project works

Written for future me, when I open this repo in six months and cannot remember
why anything is where it is.

## What this repo is

A small UI test framework for Sauce Demo (`https://www.saucedemo.com`), a public
demo shop. Five tests: login (good and bad), add to cart, sort by price, and a
full checkout. It runs locally and in GitHub Actions, headless.

## The folders, one by one

```
selenium-csharp-framework-demo/
├── .github/workflows/ci.yml
├── tests/SauceDemo.Tests/
│   ├── testsettings.json          every value a run reads: the one config seam
│   ├── Config/TestConfig.cs       loads that file; environment variables win
│   ├── Drivers/DriverFactory.cs
│   ├── Pages/…                    one class per screen, each with its Path
│   ├── TestData/Users.cs          names for the accounts in testsettings.json
│   ├── TestData/Products.cs       the products the tests pick
│   └── Tests/…
├── README.md
└── NOTES.md   (this file)
```


### `tests/SauceDemo.Tests/Tests/`

The tests. One file per area: `LoginTests`, `CartTests`, `SortingTests`,
`CheckoutTests`. A test method reads like a user journey and ends in assertions.

`BaseTest.cs` is the shared start and end of every test: it creates a browser,
sets the implicit wait to zero, opens the login page, and after the test closes
the browser. If the test failed, it takes a screenshot first and attaches it to
the result.

Every test gets its own browser, so nothing depends on the order they run in.

### `tests/SauceDemo.Tests/Pages/`

One class per screen: `LoginPage`, `InventoryPage`, `CartPage`,
`CheckoutStepOnePage`, `CheckoutStepTwoPage`, `CheckoutCompletePage`.

The rule I follow: the tests never mention a selector. Selectors live in the page
class as `private static readonly By` fields, and the page class exposes what a
person can do there, `EnterUsername`, `AddToCart(name)`, `Checkout()`,
`FillCustomerDetails(...)`. When the site changes, one page class changes and the
tests do not.

Methods that navigate return the next page object. `LoginPage.Submit()` returns an
`InventoryPage`, so a test physically cannot call a cart method before it has
reached the cart page. The compiler catches the mistake instead of the test
failing at 2am.

### `tests/SauceDemo.Tests/Pages/BasePage.cs`

Everything the pages share, and the reason there is no `Thread.Sleep` in this
project:

- `WaitForVisible` / `WaitForClickable`, poll until the element is really there
  and usable, treating "not found yet" and "stale" as "try again".
- `TextOf` / `TextsOf`, read text inside the wait, so a re-render cannot make the
  read fail.
- `Click`, click, and retry once if the element was replaced underneath.
- `ClickAndWaitForNavigation`, click something that navigates, wait for the URL,
  and retry the click up to three times, because this app re-renders its header and
  a re-render can swallow a click.
- `GoTo(path)`, open a page by URL. Used for the cart, see the quirk below.

The timeout comes from `TestConfig.WaitTimeoutSeconds` (default 10 seconds), so
there is one number to change on a slow machine.

### `tests/SauceDemo.Tests/Drivers/DriverFactory.cs`

Builds the browser: Chrome by default, Firefox if `BROWSER=firefox`, headless
unless `HEADLESS=false`. It adds the flags a Linux CI agent needs
(`--no-sandbox`, `--disable-dev-shm-usage`). There are no driver binaries in the
repo: Selenium 4 downloads the right one with Selenium Manager on first run.

### `tests/SauceDemo.Tests/testsettings.json` and `Config/TestConfig.cs`

The one seam between the tests and a run. The file holds everything a run might want
to change: `baseUrl`, `browser`, `headless`, the five timeouts, the demo accounts and
the checkout customer details. `TestConfig` loads it once and exposes it typed
(`TestConfig.BaseUrl`, `TestConfig.Timeouts`, `TestConfig.User("standard")`,
`TestConfig.Customer`), so nothing else in the project reads a file or an environment
variable.

Precedence: environment variable (what CI sets) over the file (what I edit locally)
over the defaults compiled into `TestConfig` (so the suite still runs if the file is
missing). `TEST_SETTINGS_FILE` points at a different file entirely.

The values are read once, on first use, which is why `TestConfig` is static and
read-only: a test cannot change a run's settings halfway through it.

### `tests/SauceDemo.Tests/TestData/`

Data the tests name, with the values somewhere else:

- `Users.cs`: `Users.Standard`, `Users.LockedOut`, `Users.Problem`,
  `Users.PerformanceGlitch`, each a `UserAccount` read from `testsettings.json`. The
  accounts are the ones Sauce Demo publishes on its own login page: public demo
  credentials, no real system.
- `Products.cs`: the products the tests pick, so a rename is one edit.

A test says `Users.Standard` or `Products.Backpack`; it never says `"standard_user"`.

### What each layer owns, and why

The dependency direction only goes one way, and that is the whole architecture:

```
Tests  ->  Pages  ->  BasePage  ->  WebDriver
                    Drivers (creates the WebDriver)
Config (read by everyone, depends on nothing)
```

| Class | Owns | Does not own | Why the line is there |
| --- | --- | --- | --- |
| `Tests/*Tests.cs` | What to check, and in what order | Any selector, any wait, any browser setup | A test should read as a user journey. If a test mentions a CSS selector, the selector is in the wrong place. |
| `Tests/BaseTest.cs` | The start and end of every test | Page-specific knowledge | One browser per test, a clean implicit wait, the login page open, a screenshot on failure. Written once, inherited five times. |
| `Pages/*Page.cs` | The selectors of one screen, and the actions a user can take there | Assertions, navigation decisions | When the app changes, exactly one file changes. |
| `Pages/BasePage.cs` | Waiting, clicking, typing, reading text | Anything about a specific screen | The timing logic lives in one place, so five page classes cannot invent five different ideas of "wait". |
| `Drivers/DriverFactory.cs` | Creating the browser | What happens in it | Browser choice and headless mode are configuration, not test logic. |
| `testsettings.json` + `Config/TestConfig.cs` | The values a run needs | Any behaviour | One place to look when a setting is wrong: the file has the values, `TestConfig` reads them once, and environment variables override them. |
| `TestData/*.cs` | Names for the demo accounts and products | Nothing else | Test data is data, and its values live in `testsettings.json`, so a test reads a name instead of a string. |

The rule I use to decide where something goes: **if it would change when the page
changes, it is a page concern; if it would change when the test's intent changes, it is
a test concern.**

### What each page class exposes

Every page method either returns `this`-equivalent behaviour through a chain or the
next page object:

| Class | Methods | Returns |
| --- | --- | --- |
| `LoginPage` | `Open()`, `EnterUsername()`, `EnterPassword()` | `LoginPage` (still on the same screen) |
| `LoginPage` | `Submit()` | `InventoryPage` (a valid login navigates) |
| `LoginPage` | `SubmitExpectingFailure()` | `LoginPage` (a rejected login stays put) |
| `LoginPage` | `ErrorMessageText`, `IsErrorDisplayed` | values to assert on |
| `InventoryPage` | `AddToCart(name)`, `SortBy(option)` | `InventoryPage` |
| `InventoryPage` | `OpenCart()` | `CartPage` |
| `InventoryPage` | `ProductNames`, `ProductPrices`, `CartItemCount`, `Title` | values to assert on |
| `CartPage` | `Checkout()` | `CheckoutStepOnePage` |
| `CartPage` | `ItemNames`, `ItemCount` | values |
| `CheckoutStepOnePage` | `FillCustomerDetails(..)`, `Continue()` | itself, then `CheckoutStepTwoPage` |
| `CheckoutStepTwoPage` | `Finish()` | `CheckoutCompletePage` |
| `CheckoutStepTwoPage` | `ItemTotalText`, `TaxText`, `GrandTotalText` | values |
| `CheckoutCompletePage` | `ConfirmationHeader`, `ConfirmationText` | values |

The pattern: **a method returns the page you are on when it finishes.** Same rule as a
fluent chain, written as page objects. That is why a test cannot check out before it has
opened the cart: `Checkout()` does not exist on `InventoryPage`.

### How a wait resolves in BasePage

There is no `Thread.Sleep` in this project. Four helpers cover every case:

1. **`WaitForVisible(locator)`**: polls until the element exists and is displayed.
   `NoSuchElementException` and `StaleElementReferenceException` are caught inside the
   poll and treated as "not ready", not as failure. On timeout it throws with the
   locator and the timeout in the message.
2. **`WaitForClickable(locator)`**: the same, plus `Enabled`. Used by `Click`.
3. **`TextOf` / `TextsOf`**, read the text *inside* the wait. This matters: if the
   element is found and then replaced by a re-render before `.Text` is read, the read
   throws stale. Reading inside the poll makes the read atomic with respect to the
   page's re-renders.
4. **`ClickAndWaitForNavigation(locator, urlFragment)`**: clicks, then waits for the
   URL, and retries the whole click up to three times if the URL did not change. Used
   for login, checkout, continue and finish. The retry exists because this app
   re-renders and can swallow a click; the condition is always the URL, so a real
   navigation bug still fails the test.

The budget comes from the `timeouts` group in `testsettings.json`: `waitSeconds` (10),
`navigationSeconds` (3, how long one click gets to change the URL), `clickAttempts` (3),
`pageLoadSeconds` (30) and `cartUpdateSeconds` (5). Each is overridable with an
environment variable, so a slow machine raises one number in one place.


## Where to add things

Three recipes: a new test, a new page, a new config value. Everything else in this file
explains why the pieces are shaped this way.

### A new test

Add a method to the file for its area in `tests/SauceDemo.Tests/Tests/`, inheriting
`BaseTest`:

```csharp
[Test]
public void AddingAProduct_ShowsItInTheCart()
{
    var inventory = LoginPage.SignIn(Users.Standard).AddToCart(Products.Backpack);

    Assert.That(inventory.CartItemCount, Is.EqualTo(1));
}
```

`BaseTest` gives the test a fresh browser already sitting on the login page, and a
screenshot if it fails. `Users.Standard` and `Products.Backpack` are names for values in
`testsettings.json` and `TestData/Products.cs`: a test carries no username, no password
and no product string of its own. A new area means a new file, `<Area>Tests.cs`, with
`[TestFixture]` and `[Category("<Area>")]`. If the test needs a screen that does not
exist yet, see below.

### A new page

1. Add `tests/SauceDemo.Tests/Pages/MyPage.cs`, extending `BasePage`, with its route as a
   `Path` constant, its selectors as `private static readonly By` fields, and its actions
   as methods that return the next page object:

```csharp
public sealed class MyPage : BasePage
{
    public const string Path = "my-page.html";

    private static readonly By Heading = By.CssSelector(".title");

    public MyPage(IWebDriver driver) : base(driver, Path) { }

    public string Title => TextOf(Heading);

    public InventoryPage Back() => new InventoryPage(Driver);
}
```

2. Add one method to the page that leads to it, returning `MyPage`:

```csharp
public MyPage OpenMyPage()
{
    ClickAndWaitForNavigation(MyPageLink, MyPage.Path);
    return new MyPage(Driver);
}
```

Nothing else changes: `BaseTest` does not need to know about it, and no test imports a
selector. `MyPage.Path` is the same constant the navigation helper waits on and the same
one `IsCurrentPage` compares, which is why a new page declares its route once.

### A new config value

The value goes in `tests/SauceDemo.Tests/testsettings.json`, and the accessor goes in
`tests/SauceDemo.Tests/Config/TestConfig.cs`, with the matching property on the private
`RunSettings` class in the same file:

```json
"retryCount": 0
```

```csharp
public static int RetryCount => Settings.RetryCount;
```

Use it as `TestConfig.RetryCount`. If CI has to override it, add the environment
variable in `ApplyEnvironmentOverrides` in the same file and set it in
`.github/workflows/ci.yml`. Nothing else in the project reads a file or
`Environment.GetEnvironmentVariable`, and that is the rule that keeps the config seam
honest.

## One test, end to end, from the driver factory to the assertion

`CheckoutTests.StandardUser_CanCompleteACheckout`, with nothing skipped:

1. **NUnit starts the test.** `BaseTest.SetUp` runs first.
2. **`DriverFactory.Create()`** reads `TestConfig.Browser` and `TestConfig.Headless`
   (from `testsettings.json`, or `BROWSER` / `HEADLESS` if those are set), builds
   `ChromeOptions` with `--headless=new`, `--window-size`, `--no-sandbox`,
   `--disable-dev-shm-usage`, `--disable-gpu`, and starts a `ChromeDriver`. Selenium
   Manager resolves the matching driver.
3. **Timeouts are set.** `ImplicitWait = 0` on purpose: a non-zero implicit wait adds
   its duration to every single lookup, which makes slow tests look fast and hides real
   timing. `PageLoad` comes from `TestConfig.Timeouts.PageLoadSeconds` (30).
4. **`new LoginPage(driver).Open()`** navigates to `BASE_URL` and waits for the login
   button to be visible, so the test cannot start typing into a page that has not
   loaded.
5. **`SignIn(Users.Standard)`** fills the form from the account in `testsettings.json`
   (`EnterCredentials` types it; `EnterUsername` / `EnterPassword` are still there for a
   test that wants one field), then submits.
6. **`Submit()`** clicks, waits for the URL to contain `InventoryPage.Path`
   (`inventory.html`), and returns an `InventoryPage`.
7. **`AddToCart(Products.BoltTShirt)`**: waits for that product's card, clicks its
   button, waits for the card's own button to flip to "Remove" (proof the app took the
   click), then waits for the header badge to count it.
8. **`OpenCart()`** opens the cart page and waits for the URL, then returns a `CartPage`.
9. **`Checkout()`** clicks Checkout, waits for `checkout-step-one.html`, returns
   `CheckoutStepOnePage`.
10. **`FillCustomerDetails(TestConfig.Customer).Continue()`** types the three fields
    from `testsettings.json` and clicks Continue, waiting for `CheckoutStepTwoPage.Path`.
11. **Assertions on the overview:** the product is in the item list, the item total
    starts with "Item total:" and contains a currency symbol, the grand total starts
    with "Total:".
12. **`Finish()`** clicks, waits for `checkout-complete.html`, returns
    `CheckoutCompletePage`.
13. **Assertions on the confirmation:** the header is exactly "Thank you for your
    order!", the text mentions "dispatched", and `IsCurrentPage` is true: the page
    compares its own `Path`, so the test holds no URL.
14. **`TearDown`** runs. Because the outcome is not failed it skips the screenshot,
    then quits and disposes the browser. If the test had failed, it would have saved
    `screenshots/<test>-<timestamp>.png` and attached it to the result first.

## Running it

```bash
dotnet test                                  # all five, headless
HEADLESS=false dotnet test                   # watch the browser
BROWSER=firefox dotnet test                  # Firefox
dotnet test --filter TestCategory=Checkout   # one area
dotnet test --filter FullyQualifiedName~SortByPriceLowToHigh
```

The values behind those variables are in `tests/SauceDemo.Tests/testsettings.json`,
which is the file to edit for a local change; the variables exist so CI and a one-off
run can override the file without editing it.

Requirements: .NET 8 SDK and Chrome (or Firefox).

When a test fails:

- the assertion message says what was expected and what was on the page;
- a timeout message names the locator and the timeout;
- a PNG of the failure lands in `screenshots/` under the test output folder.

## What the CI workflow does, step by step

`.github/workflows/ci.yml`, triggered on every push to `main`, on every pull request
and by hand from the Actions tab:

1. **`actions/checkout@v4`**: the repository at the pushed commit.
2. **`actions/setup-dotnet@v4`**: the .NET 8 SDK.
3. **`dotnet restore`**, then **`dotnet build --no-restore -c Release`**: restore and
   compile are separate steps, so a compile error is obvious in the log instead of
   buried in restore output.
4. **`dotnet test --no-build -c Release`** with `HEADLESS=true` and `BROWSER=chrome`.
   The runner already has Chrome; Selenium Manager downloads the matching driver on the
   first test. The TRX logger writes `TestResults/test-results.trx`.
5. **`actions/upload-artifact@v4`**: uploads `TestResults/` and the failure
   screenshots, with `if: always()`, so a red run still hands over the stack trace and
   the picture. Kept for 14 days.

So a green tick means: the code compiled on a clean machine and five tests drove a real
headless browser against the live site and passed. Not "it builds".

## The one quirk worth remembering

Sauce Demo's React controls sometimes ignore a real mouse click in headless Chrome,
even when the element is visible, enabled, and is the topmost element at its own
coordinates. I checked all three of those, so it is not a locator or a wait problem.
It is the demo app.

Two things I measured:

1. **Header cart icon**: a client-side route. In some sessions it does nothing at
   all, however often it is clicked; a JavaScript click on the same element works.
2. **Add to cart**: the first click in a session works; later ones are ignored. The
   button stays "Add to cart", the badge does not move, and a JavaScript click on
   the same element does work.

How the framework deals with it, without hiding it:

- **Cart entry**: not clicked. The suite fills the cart through the UI and opens
  `cart.html` by URL.
- **One add per test**: each cart test adds a single product, the click that works ,
  and then checks the badge and the cart page. No chaining a second add.
- **`AddToCart`** clicks for real first and waits for the product's own button to
  flip to "Remove". If the app ignored the click, it falls back to a script click,
  which the app does honour. It never re-clicks a product that is already in the
  cart, because that would remove it.

If a timeout ever appears in `AddToCart`, that is this quirk on a slower machine:
look at the failure screenshot first, then raise `WAIT_TIMEOUT_SECONDS`.
