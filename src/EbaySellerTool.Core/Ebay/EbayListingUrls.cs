using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Core.Ebay;

public static class EbayListingUrls
{
    private const string SandboxSiteRoot = "https://sandbox.ebay.com/";

    private static readonly IReadOnlyDictionary<string, string> ProductionSiteRoots = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["EBAY_AU"] = "https://www.ebay.com.au/",
        ["EBAY_US"] = "https://www.ebay.com/",
        ["EBAY_GB"] = "https://www.ebay.co.uk/"
    };

    public static string? ForListing(string listingId, EbayOptions options) =>
        ForListing(listingId, options.Environment, options.MarketplaceId);

    public static string? ForListing(string listingId, EbayEnvironment environment, string marketplaceId) =>
        SiteRoot(environment, marketplaceId) is { } root ? $"{root}itm/{listingId}" : null;

    /// <summary>
    /// The same search on the eBay website: Buy It Now, located in the seller's country, cheapest price + postage first.
    /// </summary>
    public static string? ForSearch(string keywords, EbayOptions options) =>
        SiteRoot(options.Environment, options.MarketplaceId) is { } root
            ? $"{root}sch/i.html?_nkw={Uri.EscapeDataString(keywords)}&LH_BIN=1&LH_PrefLoc=1&_sop=15"
            : null;

    private static string? SiteRoot(EbayEnvironment environment, string marketplaceId) =>
        environment == EbayEnvironment.Sandbox ? SandboxSiteRoot : ProductionSiteRoots.GetValueOrDefault(marketplaceId);
}
