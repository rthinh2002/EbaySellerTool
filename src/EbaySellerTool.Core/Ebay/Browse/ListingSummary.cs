namespace EbaySellerTool.Core.Ebay.Browse;

/// <param name="ShippingCost">Cheapest postage to the search's postcode; null when eBay didn't quote it.</param>
public sealed record ListingSummary(string Title, decimal Price, decimal? ShippingCost, string Currency, string? ItemWebUrl, string? Seller)
{
    public decimal? TotalCost => ShippingCost is { } shipping ? Price + shipping : null;
}
