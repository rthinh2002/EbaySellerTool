namespace EbaySellerTool.Core.Pricing;

public interface IPriceSuggester
{
    /// <summary>Searches eBay for the card and suggests a price from the cheapest matching listings.</summary>
    /// <exception cref="ArgumentException">The game, name or number is missing (see <see cref="PriceSuggestionQuery.Build"/>).</exception>
    /// <exception cref="Ebay.EbayApiException">eBay refused or failed the search.</exception>
    Task<PriceSuggestion> SuggestAsync(string game, string cardName, string cardNumber, CancellationToken cancellationToken);
}
