using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Listings;

/// <summary>Cards that are live on eBay, across all batches, newest first.</summary>
public sealed class ListingQuery(SellerToolDbContext db, BatchEvaluator evaluator, IOptions<EbayOptions> ebayOptions)
{
    private readonly EbayOptions _ebay = ebayOptions.Value;

    public async Task<IReadOnlyList<ListedCardDto>> ListAsync(CancellationToken cancellationToken)
    {
        // Whole batches are loaded because rules such as duplicate SKUs look across every card in a batch.
        var batches = await db.Batches.Include(batch => batch.Cards).AsNoTracking()
            .Where(batch => batch.Cards.Any(card => card.ListingId != null))
            .ToListAsync(cancellationToken);

        return
        [
            .. batches
                .SelectMany(batch => ToListedCards(batch, evaluator.Evaluate(batch.Cards)))
                .OrderByDescending(card => card.ListedAt)
                .ThenBy(card => card.CardId)
        ];
    }

    private IEnumerable<ListedCardDto> ToListedCards(Batch batch, IReadOnlyDictionary<int, CardEvaluation> evaluations) =>
        batch.Cards
            .Where(card => card.ListingId is not null)
            .Select(card => ToListedCard(batch, card, evaluations[card.Id]));

    private ListedCardDto ToListedCard(Batch batch, BatchCard card, CardEvaluation evaluation) => new(
        card.Id,
        batch.Id,
        batch.Name,
        evaluation.Listing?.Sku ?? card.Sku,
        evaluation.Listing?.Title ?? card.Title,
        card.Price,
        card.Quantity,
        card.ListingId!,
        EbayListingUrls.ForListing(card.ListingId!, _ebay),
        card.ListedAt,
        card.ListedAt is null || card.UpdatedAt > card.ListedAt,
        [.. evaluation.Errors.Select(error => new CardErrorDto(error.Column, error.Message))]);
}
