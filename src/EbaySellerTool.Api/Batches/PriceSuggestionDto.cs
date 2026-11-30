using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;

namespace EbaySellerTool.Api.Batches;

/// <param name="Query">The eBay search the suggestion is for; the UI uses it to ask only once per card version.</param>
/// <param name="Price">The lowest total (price + postage) among matching listings, when there were any.</param>
/// <param name="SearchUrl">The card's own search (game, name and number) on the eBay website.</param>
public sealed record PriceSuggestionDto(
    PriceSuggestionState State,
    string Query,
    decimal? Price,
    int ListingCount,
    decimal? LowestTotal,
    decimal? HighestTotal,
    string? SearchUrl,
    string? Error)
{
    /// <returns>Null until the card has a game, name and number to search for.</returns>
    public static PriceSuggestionDto? For(BatchCard card, EbayOptions ebayOptions)
    {
        if (card.PriceSuggestionQuery is not { } query)
        {
            return null;
        }

        var searchUrl = EbayListingUrls.ForSearch(query, ebayOptions);

        return card.CurrentPriceSuggestion is { } suggestion
            ? new PriceSuggestionDto(
                ToState(suggestion.Status),
                query,
                suggestion.SuggestedPrice,
                suggestion.ListingCount,
                suggestion.LowestTotal,
                suggestion.HighestTotal,
                searchUrl,
                suggestion.Error)
            : new PriceSuggestionDto(PriceSuggestionState.Pending, query, null, 0, null, null, searchUrl, null);
    }

    private static PriceSuggestionState ToState(PriceSuggestionStatus status) => status switch
    {
        PriceSuggestionStatus.Suggested => PriceSuggestionState.Suggested,
        PriceSuggestionStatus.NoListings => PriceSuggestionState.NoListings,
        PriceSuggestionStatus.Failed => PriceSuggestionState.Failed,
        PriceSuggestionStatus.Accepted => PriceSuggestionState.Accepted,
        PriceSuggestionStatus.Rejected => PriceSuggestionState.Rejected,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown price suggestion status.")
    };
}
