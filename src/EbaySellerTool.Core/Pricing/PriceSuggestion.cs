namespace EbaySellerTool.Core.Pricing;

/// <summary>
/// What the same card costs on eBay right now: the lowest total (price + postage) among live listings.
/// These are asking prices, not sold prices.
/// </summary>
/// <param name="Query">The search built from the card's game, name and number.</param>
/// <param name="ListingCount">How many sellers the price and range are based on; few makes it less reliable.</param>
public sealed record PriceSuggestion(
    string Query,
    decimal? Price,
    int ListingCount,
    decimal? LowestTotal,
    decimal? HighestTotal)
{
    public bool HasPrice => Price is not null;
}
