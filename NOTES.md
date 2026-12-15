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
│   ├── Config/TestConfig.cs
│   ├── Drivers/DriverFactory.cs
│   ├── Pages/…
│   ├── TestData/Users.cs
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
person can do there — `EnterUsername`, `AddToCart(name)`, `Checkout()`,
`FillCustomerDetails(...)`. When the site changes, one page class changes and the
tests do not.

Methods that navigate return the next page object. `LoginPage.Submit()` returns an
`InventoryPage`, so a test physically cannot call a cart method before it has
reached the cart page. The compiler catches the mistake instead of the test
failing at 2am.

### `tests/SauceDemo.Tests/Pages/BasePage.cs`

Everything the pages share, and the reason there is no `Thread.Sleep` in this
project:

- `WaitForVisible` / `WaitForClickable` — poll until the element is really there
  and usable, treating "not found yet" and "stale" as "try again".
- `TextOf` / `TextsOf` — read text inside the wait, so a re-render cannot make the
  read fail.
- `Click` — click, and retry once if the element was replaced underneath.
- `ClickAndWaitForNavigation` — click something that navigates, wait for the URL,
  and retry the click up to three times, because this app re-renders its header and
  a re-render can swallow a click.
- `GoTo(path)` — open a page by URL. Used for the cart, see the quirk below.

The timeout comes from `TestConfig.WaitTimeoutSeconds` (default 10 seconds), so
there is one number to change on a slow machine.

### `tests/SauceDemo.Tests/Drivers/DriverFactory.cs`

Builds the browser: Chrome by default, Firefox if `BROWSER=firefox`, headless
unless `HEADLESS=false`. It adds the flags a Linux CI agent needs
(`--no-sandbox`, `--disable-dev-shm-usage`). There are no driver binaries in the
repo: Selenium 4 downloads the right one with Selenium Manager on first run.

### `tests/SauceDemo.Tests/Config/TestConfig.cs`

All settings in one place, each with a default so the suite runs with nothing
configured: `BASE_URL`, `BROWSER`, `HEADLESS`, `WAIT_TIMEOUT_SECONDS`. Anything can
be overridden with an environment variable, which is exactly what the workflow
does.

### `tests/SauceDemo.Tests/TestData/Users.cs`

The accounts Sauce Demo publishes on its own login page (`standard_user`,
`locked_out_user`, password `secret_sauce`). Public demo credentials. No real
credentials anywhere in this repo.

## One test, end to end

`CheckoutTests.StandardUser_CanCompleteACheckout`:

1. `SetUp` builds a browser and opens the login page.
2. `EnterUsername("standard_user")`, `EnterPassword(...)`, `Submit()` — `Submit`
   clicks Sign in, waits for the URL to reach `inventory.html`, and hands back an
   `InventoryPage`.
3. `AddToCart("Sauce Labs Bolt T-Shirt")` — finds that product's card, clicks its
   button, waits until the card's button flips to "Remove" (proof the app took it),
   then waits for the header badge to count it.
4. `OpenCart()` opens the cart page, `Checkout()` opens the customer form.
5. `FillCustomerDetails("Ziad", "Tester", "21611")` then `Continue()` — waits for
   the order overview.
6. The test asserts: the product is listed, and the item total and grand total are
   there.
7. `Finish()` waits for the confirmation page. The test asserts on the header text
   ("Thank you for your order!") and the URL.
8. `TearDown` closes the browser, after saving a screenshot if anything failed.

## Running it

```bash
dotnet test                                  # all five, headless
HEADLESS=false dotnet test                   # watch the browser
BROWSER=firefox dotnet test                  # Firefox
dotnet test --filter TestCategory=Checkout   # one area
dotnet test --filter FullyQualifiedName~SortByPriceLowToHigh
```

Requirements: .NET 8 SDK and Chrome (or Firefox).

When a test fails:

- the assertion message says what was expected and what was on the page;
- a timeout message names the locator and the timeout;
- a PNG of the failure lands in `screenshots/` under the test output folder.

## What the CI workflow does

`.github/workflows/ci.yml` runs on every push to `main`, every pull request, and
manually from the Actions tab:

1. checkout, install .NET 8
2. `dotnet restore`, `dotnet build -c Release`
3. `dotnet test -c Release` with `HEADLESS=true`, `BROWSER=chrome`
4. upload `TestResults/` (the `.trx` with full stack traces) and any failure
   screenshots as an artefact, even when the run fails

So a green tick means the suite really ran against the live site.

## The one quirk worth remembering

Sauce Demo's React controls sometimes ignore a real mouse click in headless Chrome,
even when the element is visible, enabled, and is the topmost element at its own
coordinates. I checked all three of those, so it is not a locator or a wait problem.
It is the demo app.

Two things I measured:

1. **Header cart icon** — a client-side route. In some sessions it does nothing at
   all, however often it is clicked; a JavaScript click on the same element works.
2. **Add to cart** — the first click in a session works; later ones are ignored. The
   button stays "Add to cart", the badge does not move, and a JavaScript click on
   the same element does work.

How the framework deals with it, without hiding it:

- **Cart entry**: not clicked. The suite fills the cart through the UI and opens
  `cart.html` by URL.
- **One add per test**: each cart test adds a single product — the click that works —
  and then checks the badge and the cart page. No chaining a second add.
- **`AddToCart`** clicks for real first and waits for the product's own button to
  flip to "Remove". If the app ignored the click, it falls back to a script click,
  which the app does honour. It never re-clicks a product that is already in the
  cart, because that would remove it.

If a timeout ever appears in `AddToCart`, that is this quirk on a slower machine:
look at the failure screenshot first, then raise `WAIT_TIMEOUT_SECONDS`.
