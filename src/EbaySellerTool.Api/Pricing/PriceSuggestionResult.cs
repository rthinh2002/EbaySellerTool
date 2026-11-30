using EbaySellerTool.Api.Batches;

namespace EbaySellerTool.Api.Pricing;

/// <param name="Suggestion">Null when the card was found but has no game, name and number to search for yet.</param>
public sealed record PriceSuggestionResult(bool IsCardFound, PriceSuggestionDto? Suggestion)
{
    public static PriceSuggestionResult CardNotFound { get; } = new(false, null);
}
