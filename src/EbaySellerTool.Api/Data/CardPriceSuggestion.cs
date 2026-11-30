using EbaySellerTool.Core.Pricing;

namespace EbaySellerTool.Api.Data;

/// <summary>The latest price suggestion for a card (see Core's PriceSuggester) and the seller's decision on it.</summary>
public sealed class CardPriceSuggestion
{
    public int BatchCardId { get; set; }

    /// <summary>The search the suggestion was made for; a different query means the card changed since.</summary>
    public required string Query { get; set; }

    public PriceSuggestionStatus Status { get; set; }
    public decimal? SuggestedPrice { get; set; }
    public int ListingCount { get; set; }
    public decimal? LowestTotal { get; set; }
    public decimal? HighestTotal { get; set; }
    public string? SearchUrl { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public void Record(PriceSuggestion suggestion, DateTimeOffset now)
    {
        Query = suggestion.Query;
        Status = suggestion.HasPrice ? PriceSuggestionStatus.Suggested : PriceSuggestionStatus.NoListings;
        SuggestedPrice = suggestion.Price;
        ListingCount = suggestion.ListingCount;
        LowestTotal = suggestion.LowestTotal;
        HighestTotal = suggestion.HighestTotal;
        SearchUrl = suggestion.SearchUrl;
        Error = null;
        UpdatedAt = now;
    }

    public void RecordFailure(string query, string error, DateTimeOffset now)
    {
        Query = query;
        Status = PriceSuggestionStatus.Failed;
        SuggestedPrice = null;
        ListingCount = 0;
        LowestTotal = null;
        HighestTotal = null;
        SearchUrl = null;
        Error = error;
        UpdatedAt = now;
    }
}
