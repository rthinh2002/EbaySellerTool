using System.Net;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Browse;
using EbaySellerTool.Tests.TestSupport;

namespace EbaySellerTool.Tests.Ebay;

public class EbayBrowseClientTests
{
    private readonly EbayClientTestContext _context = new();
    private readonly EbayBrowseClient _client;

    public EbayBrowseClientTests()
    {
        _client = new EbayBrowseClient(_context.RestClient, _context.Options);
    }

    [Fact]
    public async Task SearchAsync_SendsKeywordsFiltersAndBuyerLocation()
    {
        await _client.SearchAsync(new ListingSearch("Riftbound Pyke RAD-091/100", "183454", "4000", 25, "5037"), CancellationToken.None);

        var request = _context.Http.Requests.Single().Request;
        var url = Uri.UnescapeDataString(request.RequestUri!.Query);
        Assert.Equal("/buy/browse/v1/item_summary/search", request.RequestUri.AbsolutePath);
        Assert.Contains("q=Riftbound Pyke RAD-091/100", url);
        Assert.Contains("filter=itemLocationCountry:AU,deliveryCountry:AU,buyingOptions:{FIXED_PRICE},conditionIds:{4000}", url);
        Assert.Contains("sort=price", url);
        Assert.Contains("limit=25", url);
        Assert.Contains("category_ids=183454", url);
        Assert.Equal("contextualLocation=country%3DAU%2Czip%3D5037", request.Headers.GetValues("X-EBAY-C-ENDUSERCTX").Single());
    }

    [Fact]
    public async Task SearchAsync_ReadsPriceAndCheapestPostage()
    {
        _context.Http.RespondWith(HttpStatusCode.OK, """
            {"itemSummaries":[
              {"title":"Pyke RAD-091","price":{"value":"1.50","currency":"AUD"},
               "shippingOptions":[{"shippingCost":{"value":"2.50","currency":"AUD"}},{"shippingCost":{"value":"1.20","currency":"AUD"}}],
               "itemWebUrl":"https://www.ebay.com.au/itm/1","seller":{"username":"shop"}},
              {"title":"No postage quoted","price":{"value":"3.00","currency":"AUD"}}
            ]}
            """);

        var listings = await _client.SearchAsync(new ListingSearch("Pyke", null, null, 10, null), CancellationToken.None);

        Assert.Equal(new ListingSummary("Pyke RAD-091", 1.50m, 1.20m, "AUD", "https://www.ebay.com.au/itm/1", "shop"), listings[0]);
        Assert.Equal(2.70m, listings[0].TotalCost);
        Assert.Null(listings[1].TotalCost);
        Assert.False(_context.Http.Requests.Single().Request.Headers.Contains("X-EBAY-C-ENDUSERCTX"));
    }

    [Fact]
    public async Task SearchAsync_EbayRefuses_Throws()
    {
        _context.Http.RespondWith(HttpStatusCode.Forbidden, """{"errors":[{"errorId":1100,"message":"Access denied"}]}""");

        var exception = await Assert.ThrowsAsync<EbayApiException>(
            () => _client.SearchAsync(new ListingSearch("Pyke", null, null, 10, null), CancellationToken.None));

        Assert.Contains("Access denied", exception.Message);
    }
}
