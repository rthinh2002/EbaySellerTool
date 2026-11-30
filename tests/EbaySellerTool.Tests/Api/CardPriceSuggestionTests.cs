using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Tests.TestSupport;

namespace EbaySellerTool.Tests.Api;

public class CardPriceSuggestionTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private readonly BatchCard _card = new()
    {
        Game = "Riftbound",
        CardName = "Pyke",
        CardNumber = "RAD-091/100",
        Price = 9.99m,
        PriceSuggestion = new CardPriceSuggestion { Query = "Riftbound Pyke RAD-091/100", Status = PriceSuggestionStatus.Suggested, SuggestedPrice = 4.05m }
    };

    [Fact]
    public void AcceptPriceSuggestion_SetsPriceToSuggestion()
    {
        Assert.True(_card.AcceptPriceSuggestion(Now));

        Assert.Equal(4.05m, _card.Price);
        Assert.Equal(PriceSuggestionStatus.Accepted, _card.PriceSuggestion!.Status);
        Assert.Equal(Now, _card.UpdatedAt);
    }

    [Fact]
    public void RejectPriceSuggestion_ClearsPrice()
    {
        Assert.True(_card.RejectPriceSuggestion(Now));

        Assert.Null(_card.Price);
        Assert.Equal(PriceSuggestionStatus.Rejected, _card.PriceSuggestion!.Status);
    }

    [Fact]
    public void AcceptPriceSuggestion_CardChangedSinceSuggestion_ChangesNothing()
    {
        _card.CardNumber = "RAD-092/100";

        Assert.False(_card.AcceptPriceSuggestion(Now));
        Assert.Equal(9.99m, _card.Price);
    }

    [Fact]
    public void AcceptPriceSuggestion_AlreadyDecided_ChangesNothing()
    {
        _card.RejectPriceSuggestion(Now);

        Assert.False(_card.AcceptPriceSuggestion(Now));
        Assert.Null(_card.Price);
    }

    [Fact]
    public void For_CurrentSuggestion_ReportsIt()
    {
        var dto = PriceSuggestionDto.For(_card, TestSettings.Ebay())!;

        Assert.Equal((PriceSuggestionState.Suggested, 4.05m), (dto.State, dto.Price));
    }

    [Fact]
    public void For_SearchLink_IncludesTheCardNumber()
    {
        var dto = PriceSuggestionDto.For(_card, TestSettings.Ebay())!;

        Assert.StartsWith("https://www.ebay.com.au/sch/i.html?_nkw=Riftbound%20Pyke%20RAD-091%2F100&", dto.SearchUrl);
    }

    [Fact]
    public void For_CardChangedSinceSuggestion_IsPendingForNewQuery()
    {
        _card.CardName = "Pyke Bloodharbor Ripper";

        var dto = PriceSuggestionDto.For(_card, TestSettings.Ebay())!;

        Assert.Equal((PriceSuggestionState.Pending, "Riftbound Pyke Bloodharbor Ripper RAD-091/100"), (dto.State, dto.Query));
    }

    [Fact]
    public void For_CardWithoutNumber_HasNoSuggestion()
    {
        _card.CardNumber = null;

        Assert.Null(PriceSuggestionDto.For(_card, TestSettings.Ebay()));
    }
}
