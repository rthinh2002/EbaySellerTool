using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Browse;
using EbaySellerTool.Core.Pricing;
using EbaySellerTool.Tests.TestSupport;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Tests.Pricing;

public class PriceSuggesterTests
{
    private readonly FakeBrowseClient _browseClient = new();
    private readonly PriceSuggester _suggester;

    public PriceSuggesterTests()
    {
        _suggester = new PriceSuggester(
            _browseClient,
            new FixedPostcode("5037"),
            Options.Create(TestSettings.Ebay()),
            new TestOptionsMonitor<ListingDefaultsOptions>(TestSettings.ListingDefaults()));
    }

    [Fact]
    public async Task SuggestAsync_SearchesExactThenByNameWithCategoryUngradedAndPostcode()
    {
        await SuggestAsync();

        Assert.Equal(["Riftbound Evelynn Consuming RAD-090/167", "Riftbound Evelynn Consuming"], _browseClient.Searches.Select(search => search.Keywords));
        Assert.All(_browseClient.Searches, search => Assert.Equal(("183454", "4000", "5037"), (search.CategoryId, search.ConditionId, search.DeliveryPostcode)));
    }

    [Fact]
    public async Task SuggestAsync_SuggestsLowestTotalIncludingPostage()
    {
        _browseClient.Listings = [Listing("a", 1.00m, 2.00m), Listing("b", 2.50m, 0m), Listing("c", 9.00m, 1.00m)];

        var suggestion = await SuggestAsync();

        Assert.Equal(2.50m, suggestion.Price);
        Assert.Equal((3, 2.50m, 10.00m), (suggestion.ListingCount, suggestion.LowestTotal, suggestion.HighestTotal));
        Assert.Equal("Riftbound Evelynn Consuming RAD-090/167", suggestion.Query);
    }

    [Fact]
    public async Task SuggestAsync_ManySellers_ReportsRangeOfTenCheapest()
    {
        _browseClient.Listings = [.. Enumerable.Range(1, 12).Select(index => Listing($"seller{index}", index, 0m))];

        var suggestion = await SuggestAsync();

        Assert.Equal(1.00m, suggestion.Price);
        Assert.Equal((10, 1.00m, 10.00m), (suggestion.ListingCount, suggestion.LowestTotal, suggestion.HighestTotal));
    }

    [Fact]
    public async Task SuggestAsync_SameSellerTwice_CountsTheirCheapestOnce()
    {
        _browseClient.Listings = [Listing("shop", 1.00m, 1.00m), Listing("shop", 5.00m, 0m), Listing("other", 4.00m, 0m)];

        var suggestion = await SuggestAsync();

        Assert.Equal((2, 2.00m), (suggestion.ListingCount, suggestion.Price));
    }

    [Fact]
    public async Task SuggestAsync_IgnoresOtherCardsOtherCurrenciesAndUnknownPostage()
    {
        _browseClient.Listings =
        [
            Listing("a", 4.00m, 0m),
            Listing("b", 0.50m, 0m) with { Title = "Evelynn Consuming RAD 090a/167 Alt Art" },
            Listing("c", 0.50m, 0m) with { Currency = "USD" },
            Listing("d", 0.50m, null)
        ];

        var suggestion = await SuggestAsync();

        Assert.Equal((1, 4.00m), (suggestion.ListingCount, suggestion.Price));
    }

    [Fact]
    public async Task SuggestAsync_NothingMatches_HasNoPrice()
    {
        var suggestion = await SuggestAsync();

        Assert.False(suggestion.HasPrice);
        Assert.Equal(0, suggestion.ListingCount);
        Assert.StartsWith("https://www.ebay.com.au/sch/i.html?_nkw=Riftbound%20Evelynn%20Consuming", suggestion.SearchUrl);
    }

    private Task<PriceSuggestion> SuggestAsync() =>
        _suggester.SuggestAsync("Riftbound", "Evelynn Consuming", "RAD-090/167", CancellationToken.None);

    private static ListingSummary Listing(string seller, decimal price, decimal? shipping) =>
        new("Evelynn, Consuming RAD 090/167 Epic Foil Riftbound", price, shipping, "AUD", $"https://www.ebay.com.au/itm/{seller}{price}", seller);

    private sealed class FakeBrowseClient : IEbayBrowseClient
    {
        public List<ListingSearch> Searches { get; } = [];

        public IReadOnlyList<ListingSummary> Listings { get; set; } = [];

        public Task<IReadOnlyList<ListingSummary>> SearchAsync(ListingSearch search, CancellationToken cancellationToken)
        {
            Searches.Add(search);
            return Task.FromResult(Listings);
        }
    }

    private sealed class FixedPostcode(string? postcode) : IDeliveryPostcodeProvider
    {
        public Task<string?> GetPostcodeAsync(CancellationToken cancellationToken) => Task.FromResult(postcode);
    }
}
