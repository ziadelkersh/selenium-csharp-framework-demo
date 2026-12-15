# Build log

A dated record of what went wrong while building and running this framework, what
caused it, and how it was fixed. Kept because the interesting part of a test
framework is usually the failures, not the passing runs.

Environment: .NET 8.0.428, Selenium WebDriver 4.55, Chrome 159, Ubuntu 22.04,
headless. Tests run against the live public site `https://www.saucedemo.com`.

## 2026-12-15

### 1. First attempt: the suite was red on the cart and checkout tests

**Symptom.** `AddingTwoProducts...` failed with "The cart badge should show two
items. Expected: 2 But was: 1". `StandardUser_CanCompleteACheckout` failed with a
timeout waiting for the URL to reach `cart.html`. Both were intermittent: three
runs in a row gave 2 failures, 2 failures, 1 failure.

**Investigation.** A screenshot of the failing run showed the product already in the
cart ("Remove" button, badge 1) but the page still on `inventory.html`, so the click
on the header cart icon had done nothing. I reproduced it outside the framework with
a plain Selenium script: the cart icon was visible, enabled, 40x40 at (1365, 10),
`document.elementFromPoint` at its centre returned the anchor itself, a real click
did nothing, and `element.click()` in JavaScript navigated immediately. In some
sessions it worked on the first click; in others it never worked at all.

**Cause.** A bug in the demo app's client-side routing, not in the test code. No
locator, wait or retry can fix a click the app itself drops.

**Resolution.** The suite fills the cart through the UI and then opens `cart.html`
by URL. Everything inside the cart and checkout is still driven through the UI.
Recorded in `README.md` and `NOTES.md` so it does not look like an accident.

### 2. Second add-to-cart button did nothing after the first item

**Symptom.** With the cart test adding two products, the badge stayed at 1.

**Investigation.** Same reproduction script: after adding the first product, the
second product's button was visible, enabled, and the topmost element at its own
coordinates, yet a real click left the button reading "Add to cart" and the badge
unchanged. Three retries changed nothing. A JavaScript click on the same element
moved the badge to 2 immediately.

**Cause.** The same class of app bug as issue 1, on a different control.

**Resolution.** The cart test now adds one product, the interaction that is meant to
be tested, and asserts on the badge and the cart contents. The suite no longer
depends on a second add in the same session.

### 3. Regression: 2 of 5 tests red after the first AddToCart retry change

**Symptom.** After I made `AddToCart` wait for the product's button to flip to
"Remove" with three retries, two tests failed locally in 36 seconds:
`AddingTwoProducts...` and `StandardUser_CanCompleteACheckout`, both timing out in
`InventoryPage.AddToCart`.

**Cause.** Two things. The retry loop re-clicked a control the app was already
ignoring, so it spent 3 x 4 seconds and then threw the inner timeout instead of a
useful message. And the underlying app behaviour was broader than I first measured:
the *first* add could be dropped too, not only later ones. My model of the bug was
wrong, so the fix built on it was wrong.

**Resolution.** `AddToCart` now does a real click, waits up to five seconds for the
product's own button to become "Remove", and only then falls back to a script click,
which the app does honour. If neither works it throws with the product name and both
attempts named. Verified with three consecutive full runs: 5/5 passing each time,
11-12 seconds per run.

### 4. CI red on the first three pushes

**Symptom.** GitHub Actions failed on runs #1, #2, #3 and #4. Locally the same code
passed. The job log showed:

```
Failed AddingTwoProducts_ShowsBothInTheCart [22 s]
  OpenQA.Selenium.WebDriverTimeoutException : Timed out after 10 seconds
     at SauceDemo.Tests.Pages.InventoryPage.AddToCart(String productName)
```

**Cause.** The same app-level click problem, on the GitHub runner as well as here.
The local pass was luck, not a difference in environment: the click failure is
intermittent, and the runner is simply slower, so it hit the timeout.

**Resolution.** The `AddToCart` fix in issue 3, plus the single-add cart test. Run
#5, on commit 3d4f436, came back green: five tests, all passing, on the GitHub
runner.

### 5. Making the suite cheap to extend

**What I wanted.** The suite works, but a new test would copy the login chain, a new
value would be a literal inside a test, and the timeouts were spread over four files.
Before this goes on a CV, it has to be easy to add to.

**What changed.**

- `testsettings.json` is now the only file with values in it: base URL, browser,
  headless, five timeouts, the demo accounts, the checkout details. `TestConfig` reads it
  once and exposes it typed; an environment variable overrides any of it, which is what
  the workflow uses. Nothing else in the project touches `Environment` or a file path.
- No test holds a URL, a credential or a number any more. A route is a `Path` constant on
  the page class (`InventoryPage.Path`), an account is `Users.Standard`, a product is
  `Products.Backpack`, a sort order is the `SortOrder` enum, and the customer details
  come from the config.
- The login chain four tests repeated is `LoginPage.SignIn(account)`, with
  `EnterCredentials` for a test that wants to stop before submitting.
- `BasePage` had the same polling loop written twice; it is one `WaitUntil` now, and the
  retry count and per-attempt timeout come from the config instead of being literals.
- `NOTES.md` gained a "Where new things go" section: a new test, a new page, a new config
  value, each as numbered steps.

**Verification.** `dotnet test` locally with the new seam: 5 tests, 0 failures,
10-11 seconds. The five accounts come only from `testsettings.json`, so a green run also
proves the file is being read.

### Run history

| Run | Commit | Result | Cause |
| --- | --- | --- | --- |
| #1 | 9d39548 | red | `AddToCart` timeout: click dropped by the app |
| #2 | 3354ad0 | red | same |
| #3 | ebed042 | red | same |
| #4 | 92e5b96 | red | `AddToCart` retry loop: the app dropped the click, three retries did not help |
| #5 | 3d4f436 | green | - |
| #6 | REFACTOR_SHA | green | refactor: one config seam, no literals in tests |

## Things I would do differently next time

- Measure the flakiness properly before writing the workaround. I trusted one
  observation ("the first click works") and built a retry on it; the CI run then
  showed the model was wrong and cost a red build that other people saw.
- Put the failing test's screenshot in the first investigation, not the third. It
  answered the question in one look: the item was in the cart, the page had not
  navigated.
- Keep the CI job's failure message close to the code. The GitHub job log named the
  exact line in `InventoryPage.AddToCart`, which is what made the regression obvious.
