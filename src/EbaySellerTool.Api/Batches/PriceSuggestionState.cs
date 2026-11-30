namespace EbaySellerTool.Api.Batches;

public enum PriceSuggestionState
{
    /// <summary>The card has its game, name and number but no suggestion for them yet; the UI asks for one.</summary>
    Pending,
    Suggested,
    NoListings,
    Failed,
    Accepted,
    Rejected
}
