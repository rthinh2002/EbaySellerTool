namespace EbaySellerTool.Core.Pricing;

/// <summary>
/// What similar cards cost on eBay right now: the median total (price + postage) of the cheapest live listings.
/// These are asking prices, not sold prices.
/// </summary>
/// <param name="Query">The search built from the card's game, name and number.</param>
/// <param name="ListingCount">How many listings the price is based on; few listings make it less reliable.</param>
/// <param name="SearchUrl">The same search on the eBay website, to check the listings by eye.</param>
public sealed record PriceSuggestion(
    string Query,
    decimal? Price,
    int ListingCount,
    decimal? LowestTotal,
    decimal? HighestTotal,
    string? SearchUrl)
{
    public bool HasPrice => Price is not null;
}
