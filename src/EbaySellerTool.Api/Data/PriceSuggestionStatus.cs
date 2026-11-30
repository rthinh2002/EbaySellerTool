namespace EbaySellerTool.Api.Data;

public enum PriceSuggestionStatus
{
    /// <summary>A price is waiting for the seller to accept or reject it.</summary>
    Suggested,

    /// <summary>No matching listings were found, so there is nothing to suggest.</summary>
    NoListings,

    /// <summary>The eBay search failed; see the error.</summary>
    Failed,

    /// <summary>The seller took the suggested price.</summary>
    Accepted,

    /// <summary>The seller turned it down, which also cleared the card's price.</summary>
    Rejected
}
