using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Pricing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Pricing;

/// <summary>Searches eBay for a card's price and saves the suggestion, so it is shown again after a reload.</summary>
public sealed class PriceSuggestionService(
    SellerToolDbContext db,
    IPriceSuggester priceSuggester,
    IOptions<EbayOptions> ebayOptions,
    TimeProvider timeProvider,
    ILogger<PriceSuggestionService> logger)
{
    public async Task<PriceSuggestionResult> SuggestAsync(int batchId, int cardId, CancellationToken cancellationToken)
    {
        var card = await db.BatchCards
            .Include(candidate => candidate.PriceSuggestion)
            .FirstOrDefaultAsync(candidate => candidate.Id == cardId && candidate.BatchId == batchId, cancellationToken);

        if (card is null)
        {
            return PriceSuggestionResult.CardNotFound;
        }

        if (card.PriceSuggestionQuery is not { } query)
        {
            return new PriceSuggestionResult(true, null);
        }

        var suggestion = card.PriceSuggestion ??= new CardPriceSuggestion { Query = query };
        await RecordSearchAsync(card, suggestion, query, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        return new PriceSuggestionResult(true, PriceSuggestionDto.For(card, ebayOptions.Value));
    }

    // A failed search is saved rather than thrown, so the card shows the reason instead of being asked about again and again.
    private async Task RecordSearchAsync(BatchCard card, CardPriceSuggestion suggestion, string query, CancellationToken cancellationToken)
    {
        try
        {
            var result = await priceSuggester.SuggestAsync(card.Game!, card.CardName!, card.CardNumber!, cancellationToken);
            suggestion.Record(result, timeProvider.GetUtcNow());
        }
        catch (EbayApiException exception)
        {
            logger.LogWarning("Price suggestion for card {CardId} ({Query}) failed: {Message}", card.Id, query, exception.Message);
            suggestion.RecordFailure(query, exception.Message, timeProvider.GetUtcNow());
        }
    }
}
