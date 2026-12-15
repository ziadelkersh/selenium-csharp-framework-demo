namespace SauceDemo.Tests.Pages;

/// <summary>
/// The ways the product list can be sorted. The page object owns the text each one
/// shows, so a test names the intent and never the label.
/// </summary>
public enum SortOrder
{
    NameAToZ,
    NameZToA,
    PriceLowToHigh,
    PriceHighToLow
}
