using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Api.Runs;

/// <summary>Saves each card's outcome on the run and copies successful listings onto the cards.</summary>
public static class RunOutcomeRecorder
{
    public static void Record(ListingRun run, IReadOnlyList<BatchCard> cards, IEnumerable<ListingOutcome> outcomes, DateTimeOffset listedAt)
    {
        // Outcomes use the card ID as their row number (see BatchCardRows).
        var cardsById = cards.ToDictionary(card => card.Id);

        foreach (var outcome in outcomes.OrderBy(outcome => cardsById.GetValueOrDefault(outcome.RowNumber)?.Position ?? int.MaxValue))
        {
            var card = cardsById.GetValueOrDefault(outcome.RowNumber);
            run.Items.Add(ToItem(outcome, card));

            if (card is not null && outcome.Status is ListingStatus.Listed or ListingStatus.Revised)
            {
                RecordListing(card, outcome, listedAt);
            }
        }
    }

    private static ListingRunItem ToItem(ListingOutcome outcome, BatchCard? card) => new()
    {
        BatchCardId = card?.Id,
        Sku = outcome.Sku ?? card?.Sku,
        Title = outcome.Title ?? card?.Title ?? card?.CardName,
        Status = outcome.Status,
        ListingId = outcome.ListingId,
        OfferId = outcome.OfferId,
        Errors = JoinMessages(outcome.Errors),
        Warnings = JoinMessages(outcome.Warnings)
    };

    // listedAt is when the run read the cards, so an edit made while the run was going still shows as unsent.
    private static void RecordListing(BatchCard card, ListingOutcome outcome, DateTimeOffset listedAt)
    {
        card.ListingId = outcome.ListingId ?? card.ListingId;
        card.OfferId = outcome.OfferId ?? card.OfferId;
        card.ListedAt = listedAt;
    }

    private static string? JoinMessages(IReadOnlyList<string> messages) =>
        messages.Count == 0 ? null : string.Join(ListingRunItem.MessageSeparator, messages);
}
