using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;

namespace EbaySellerTool.Api.Runs;

public static class RunCardSelector
{
    /// <summary>
    /// Without <paramref name="requestedCardIds"/>, every card that is ready and not yet listed. With them, the requested
    /// cards that have no errors, including listed ones, so their changes can be sent to eBay.
    /// </summary>
    public static IReadOnlyList<BatchCard> Select(
        IEnumerable<BatchCard> cards, IReadOnlyDictionary<int, CardEvaluation> evaluations, IReadOnlyCollection<int>? requestedCardIds)
    {
        var candidates = cards.OrderBy(card => card.Position);

        return requestedCardIds is null
            ? [.. candidates.Where(card => evaluations[card.Id].Status == CardStatus.Ready)]
            : [.. candidates.Where(card => requestedCardIds.Contains(card.Id) && evaluations[card.Id].Status != CardStatus.NeedsAttention)];
    }
}
