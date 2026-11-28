using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Runs;

namespace EbaySellerTool.Tests.Api;

public class RunCardSelectorTests
{
    private readonly BatchCard[] _cards = [Card(1), Card(2), Card(3)];

    private readonly Dictionary<int, CardEvaluation> _evaluations = new()
    {
        [1] = Evaluation(CardStatus.Ready),
        [2] = Evaluation(CardStatus.Listed),
        [3] = Evaluation(CardStatus.NeedsAttention)
    };

    [Fact]
    public void Select_NoRequestedCards_ChoosesReadyCardsOnly()
    {
        var chosen = RunCardSelector.Select(_cards, _evaluations, requestedCardIds: null);

        Assert.Equal([1], chosen.Select(card => card.Id));
    }

    [Fact]
    public void Select_RequestedCards_IncludesListedAndSkipsCardsWithErrors()
    {
        var chosen = RunCardSelector.Select(_cards, _evaluations, [2, 3]);

        Assert.Equal([2], chosen.Select(card => card.Id));
    }

    [Fact]
    public void Select_ReturnsCardsInBatchOrder()
    {
        _cards[0].Position = 9;

        var chosen = RunCardSelector.Select(_cards, _evaluations, [1, 2]);

        Assert.Equal([2, 1], chosen.Select(card => card.Id));
    }

    private static BatchCard Card(int id) => new() { Id = id, Position = id };

    private static CardEvaluation Evaluation(CardStatus status) => new(status, [], Listing: null);
}
