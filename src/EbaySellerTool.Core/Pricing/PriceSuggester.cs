using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Browse;
using EbaySellerTool.Core.Ebay.Inventory;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Core.Pricing;

/// <summary>
/// Suggests a price from the cheapest live listings of the same card in the seller's country: the median of up to
/// <see cref="SampleSize"/> lowest totals (price + postage), one listing per seller. The median keeps one damaged card
/// or typo price from dragging the suggestion down; one per seller keeps a shop with many copies from dominating it.
/// </summary>
public sealed class PriceSuggester(
    IEbayBrowseClient browseClient,
    IDeliveryPostcodeProvider postcodeProvider,
    IOptions<EbayOptions> ebayOptions,
    IOptionsMonitor<ListingDefaultsOptions> listingDefaults) : IPriceSuggester
{
    public const int SampleSize = 10;

    // Results include other cards and listings without postage, so fetch more than the sample to fill it.
    private const int SearchLimit = 50;

    private readonly EbayOptions _ebay = ebayOptions.Value;

    public async Task<PriceSuggestion> SuggestAsync(string game, string cardName, string cardNumber, CancellationToken cancellationToken)
    {
        var query = PriceSuggestionQuery.Build(game, cardName, cardNumber)
            ?? throw new ArgumentException("A price suggestion needs the card's game, name and number.");
        var postcode = await postcodeProvider.GetPostcodeAsync(cancellationToken);

        // Sellers write numbers many ways ("RAD-090/167", "RAD 090", "090/167"), so the exact search misses many of them.
        // A second search on the game and name alone, narrowed by the title check, finds the rest.
        var widerQuery = PriceSuggestionQuery.Build(game, cardName)!;
        IReadOnlyList<ListingSummary> listings =
        [
            .. await SearchSameCardAsync(query, cardName, cardNumber, postcode, cancellationToken),
            .. await SearchSameCardAsync(widerQuery, cardName, cardNumber, postcode, cancellationToken)
        ];

        return Summarize(query, CheapestPerSeller(listings), EbayListingUrls.ForSearch(widerQuery, _ebay));
    }

    /// <summary>The median of up to <see cref="SampleSize"/> lowest totals, rounded to cents.</summary>
    public static decimal? MedianOfCheapest(IEnumerable<decimal> totals)
    {
        var cheapest = totals.Order().Take(SampleSize).ToList();

        if (cheapest.Count == 0)
        {
            return null;
        }

        var middle = cheapest.Count / 2;
        var median = cheapest.Count % 2 == 1 ? cheapest[middle] : (cheapest[middle - 1] + cheapest[middle]) / 2;

        return Math.Round(median, 2, MidpointRounding.AwayFromZero);
    }

    private async Task<IReadOnlyList<ListingSummary>> SearchSameCardAsync(
        string query, string cardName, string cardNumber, string? postcode, CancellationToken cancellationToken)
    {
        var search = new ListingSearch(query, listingDefaults.CurrentValue.CategoryId, EbayCardConditions.UngradedConditionId, SearchLimit, postcode);
        var listings = await browseClient.SearchAsync(search, cancellationToken);

        return [.. listings.Where(listing =>
            listing.Currency == _ebay.Currency
            && listing.TotalCost is not null
            && ListingTitleMatcher.IsSameCard(listing.Title, cardName, cardNumber))];
    }

    private static IReadOnlyList<decimal> CheapestPerSeller(IEnumerable<ListingSummary> listings) =>
        [.. listings
            .GroupBy(listing => listing.Seller ?? listing.ItemWebUrl ?? listing.Title, StringComparer.OrdinalIgnoreCase)
            .Select(sellerListings => sellerListings.Min(listing => listing.TotalCost!.Value))
            .Order()];

    private static PriceSuggestion Summarize(string query, IReadOnlyList<decimal> totals, string? searchUrl)
    {
        var cheapest = totals.Take(SampleSize).ToList();

        return cheapest.Count == 0
            ? new PriceSuggestion(query, null, 0, null, null, searchUrl)
            : new PriceSuggestion(query, MedianOfCheapest(cheapest), cheapest.Count, cheapest[0], cheapest[^1], searchUrl);
    }
}
