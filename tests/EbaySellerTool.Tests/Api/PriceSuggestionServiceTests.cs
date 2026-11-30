using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Api.Pricing;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Pricing;
using Microsoft.EntityFrameworkCore;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace EbaySellerTool.Tests.Api;

public sealed class PriceSuggestionServiceTests : IDisposable
{
    private const int BatchId = 1;
    private const int CardId = 5;

    private readonly SellerToolDbContext _db = new(new DbContextOptionsBuilder<SellerToolDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString())
        .Options);

    private readonly FakeSuggester _suggester = new();
    private readonly PriceSuggestionService _service;

    public PriceSuggestionServiceTests()
    {
        _service = new PriceSuggestionService(_db, _suggester, Options.Create(TestSettings.Ebay()), new FakeTimeProvider(), NullLogger<PriceSuggestionService>.Instance);
        _db.Batches.Add(new Batch
        {
            Id = BatchId,
            Name = "Test",
            Cards = [new BatchCard { Id = CardId, Game = "Riftbound", CardName = "Pyke", CardNumber = "RAD-091/100" }]
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task SuggestAsync_SavesSuggestionForCard()
    {
        var result = await _service.SuggestAsync(BatchId, CardId, CancellationToken.None);

        Assert.Equal((PriceSuggestionState.Suggested, 4.05m, 7), (result.Suggestion!.State, result.Suggestion.Price, result.Suggestion.ListingCount));
        var saved = await _db.Set<CardPriceSuggestion>().AsNoTracking().SingleAsync();
        Assert.Equal(("Riftbound Pyke RAD-091/100", PriceSuggestionStatus.Suggested), (saved.Query, saved.Status));
    }

    [Fact]
    public async Task SuggestAsync_EbayFails_SavesFailureWithReason()
    {
        _suggester.Error = "Searching eBay listings failed (403): Access denied";

        var result = await _service.SuggestAsync(BatchId, CardId, CancellationToken.None);

        Assert.Equal(PriceSuggestionState.Failed, result.Suggestion!.State);
        Assert.Contains("Access denied", result.Suggestion.Error);
    }

    [Fact]
    public async Task SuggestAsync_SearchAgain_ReplacesEarlierSuggestion()
    {
        await _service.SuggestAsync(BatchId, CardId, CancellationToken.None);
        _suggester.Price = null;

        var result = await _service.SuggestAsync(BatchId, CardId, CancellationToken.None);

        Assert.Equal(PriceSuggestionState.NoListings, result.Suggestion!.State);
        Assert.Single(_db.Set<CardPriceSuggestion>());
    }

    [Fact]
    public async Task SuggestAsync_CardWithoutNumber_FoundButNoSuggestion()
    {
        var card = await _db.BatchCards.SingleAsync();
        card.CardNumber = null;
        await _db.SaveChangesAsync();

        var result = await _service.SuggestAsync(BatchId, CardId, CancellationToken.None);

        Assert.True(result.IsCardFound);
        Assert.Null(result.Suggestion);
        Assert.Equal(0, _suggester.CallCount);
    }

    [Fact]
    public async Task SuggestAsync_CardInOtherBatch_NotFound()
    {
        var result = await _service.SuggestAsync(BatchId + 1, CardId, CancellationToken.None);

        Assert.False(result.IsCardFound);
    }

    public void Dispose() => _db.Dispose();

    private sealed class FakeSuggester : IPriceSuggester
    {
        public decimal? Price { get; set; } = 4.05m;

        public string? Error { get; set; }

        public int CallCount { get; private set; }

        public Task<PriceSuggestion> SuggestAsync(string game, string cardName, string cardNumber, CancellationToken cancellationToken)
        {
            CallCount++;

            if (Error is not null)
            {
                throw new EbayApiException(Error);
            }

            var query = PriceSuggestionQuery.Build(game, cardName, cardNumber)!;
            return Task.FromResult(Price is null
                ? new PriceSuggestion(query, null, 0, null, null)
                : new PriceSuggestion(query, Price, 7, 3.00m, 6.50m));
        }
    }
}
