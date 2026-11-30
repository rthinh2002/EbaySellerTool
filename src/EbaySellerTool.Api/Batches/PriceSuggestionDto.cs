using EbaySellerTool.Api.Data;

namespace EbaySellerTool.Api.Batches;

/// <param name="Query">The eBay search the suggestion is for; the UI uses it to ask only once per card version.</param>
/// <param name="Price">The median total (price + postage) of the cheapest matching listings, when there were any.</param>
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
    public static PriceSuggestionDto? For(BatchCard card)
    {
        if (card.PriceSuggestionQuery is not { } query)
        {
            return null;
        }

        return card.CurrentPriceSuggestion is { } suggestion
            ? new PriceSuggestionDto(
                ToState(suggestion.Status),
                query,
                suggestion.SuggestedPrice,
                suggestion.ListingCount,
                suggestion.LowestTotal,
                suggestion.HighestTotal,
                suggestion.SearchUrl,
                suggestion.Error)
            : new PriceSuggestionDto(PriceSuggestionState.Pending, query, null, 0, null, null, null, null);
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
