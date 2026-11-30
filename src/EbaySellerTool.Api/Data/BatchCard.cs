namespace EbaySellerTool.Api.Data;

/// <summary>
/// One card in a batch. Columns mirror the Excel sheet (see Core's ListingColumns), so cards are validated and
/// listed by the same Core pipeline as sheet rows.
/// </summary>
public sealed class BatchCard
{
    public const char ImagePathSeparator = '|';

    public int Id { get; set; }
    public int BatchId { get; set; }
    public Batch? Batch { get; set; }

    public int Position { get; set; }
    public string? Sku { get; set; }
    public string? Title { get; set; }
    public string? Game { get; set; }
    public string? CardName { get; set; }
    public string? SetName { get; set; }
    public string? CardNumber { get; set; }
    public string? Rarity { get; set; }
    public string? Language { get; set; }
    public string? CardCondition { get; set; }
    public decimal? Price { get; set; }
    public int Quantity { get; set; } = 1;
    public string? StoreCategory { get; set; }
    public string? CategoryId { get; set; }
    public string? Description { get; set; }

    /// <summary>Absolute paths of the card's local image files, separated by <see cref="ImagePathSeparator"/>.</summary>
    public string? ImagePaths { get; set; }

    public string? ListingId { get; set; }
    public string? OfferId { get; set; }
    public DateTimeOffset? ListedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public CardPriceSuggestion? PriceSuggestion { get; set; }

    /// <summary>The eBay search for this card's price, or null until its game, name and number are all filled in.</summary>
    public string? PriceSuggestionQuery => Core.Pricing.PriceSuggestionQuery.Build(Game, CardName, CardNumber);

    /// <summary>The suggestion, when it was made for the card as it is now (not before its name or number changed).</summary>
    public CardPriceSuggestion? CurrentPriceSuggestion =>
        PriceSuggestion is { } suggestion && suggestion.Query == PriceSuggestionQuery ? suggestion : null;

    /// <summary>Sets the price to the suggestion. Does nothing unless a current suggestion is waiting.</summary>
    public bool AcceptPriceSuggestion(DateTimeOffset now) => DecidePriceSuggestion(PriceSuggestionStatus.Accepted, now);

    /// <summary>Turns the suggestion down and clears the price, so the seller sets it themselves.</summary>
    public bool RejectPriceSuggestion(DateTimeOffset now) => DecidePriceSuggestion(PriceSuggestionStatus.Rejected, now);

    public IReadOnlyList<string> GetImagePaths() =>
        ImagePaths?.Split(ImagePathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];

    public void AddImagePath(string imagePath) => ImagePaths = string.Join(ImagePathSeparator, [.. GetImagePaths(), imagePath]);

    private bool DecidePriceSuggestion(PriceSuggestionStatus decision, DateTimeOffset now)
    {
        if (CurrentPriceSuggestion is not { Status: PriceSuggestionStatus.Suggested } suggestion)
        {
            return false;
        }

        Price = decision == PriceSuggestionStatus.Accepted ? suggestion.SuggestedPrice : null;
        suggestion.Status = decision;
        suggestion.UpdatedAt = now;
        UpdatedAt = now;
        return true;
    }
}
