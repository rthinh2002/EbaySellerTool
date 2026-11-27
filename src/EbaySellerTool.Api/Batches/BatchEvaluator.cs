using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Import;
using EbaySellerTool.Core.Validation;

namespace EbaySellerTool.Api.Batches;

/// <summary>Runs Core's parser and validation rules over a batch and works out each card's status.</summary>
public sealed class BatchEvaluator(ICardListingParser parser, ICardListingValidator validator)
{
    public IReadOnlyDictionary<int, CardEvaluation> Evaluate(IReadOnlyList<BatchCard> cards)
    {
        // Stored image paths are absolute, so the base directory is never used to resolve them.
        var parseResults = cards.Select(card => (Card: card, Result: parser.Parse(BatchCardRows.ToListingRow(card), AppContext.BaseDirectory))).ToList();
        var listings = parseResults.Select(entry => entry.Result.Listing).OfType<CardListing>().ToList();

        var errorsByCardId = parseResults
            .SelectMany(entry => entry.Result.Errors)
            .Concat(validator.Validate(listings))
            .Where(error => error.RowNumber is not null)
            .ToLookup(error => error.RowNumber!.Value);

        return parseResults.ToDictionary(
            entry => entry.Card.Id,
            entry => CreateEvaluation(entry.Card, entry.Result.Listing, [.. errorsByCardId[entry.Card.Id]]));
    }

    private static CardEvaluation CreateEvaluation(BatchCard card, CardListing? listing, IReadOnlyList<ValidationError> errors)
    {
        var status = errors.Count > 0
            ? CardStatus.NeedsAttention
            : card.ListingId is null ? CardStatus.Ready : CardStatus.Listed;

        return new CardEvaluation(status, errors, listing);
    }
}
