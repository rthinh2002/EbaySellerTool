namespace EbaySellerTool.Core.Ebay.Browse;

/// <summary>A search of live fixed-price listings in the seller's own country, cheapest (price + postage) first.</summary>
/// <param name="Keywords">Every word must match; eBay truncates queries over 100 characters.</param>
/// <param name="ConditionId">eBay condition ID to keep, e.g. 4000 (Ungraded) so graded slabs don't skew card prices.</param>
/// <param name="DeliveryPostcode">The buyer postcode eBay quotes postage for; postage may be missing without it.</param>
public sealed record ListingSearch(string Keywords, string? CategoryId, string? ConditionId, int Limit, string? DeliveryPostcode);
