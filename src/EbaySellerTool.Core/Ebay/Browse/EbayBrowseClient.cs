using System.Globalization;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Core.Ebay.Browse;

public sealed class EbayBrowseClient(
    [FromKeyedServices(EbayRestClient.ApplicationKey)] EbayRestClient restClient,
    IOptions<EbayOptions> ebayOptions) : IEbayBrowseClient
{
    private const string SearchPath = "buy/browse/v1/item_summary/search";
    private const string EndUserContextHeader = "X-EBAY-C-ENDUSERCTX";

    // Sorts by total cost, i.e. price plus postage, cheapest first.
    private const string CheapestFirstSort = "price";

    private readonly EbayOptions _ebay = ebayOptions.Value;

    public async Task<IReadOnlyList<ListingSummary>> SearchAsync(ListingSearch search, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, BuildUrl(search));

        // eBay only quotes postage, and sorts by price + postage correctly, when it knows where the buyer is.
        if (!string.IsNullOrWhiteSpace(search.DeliveryPostcode))
        {
            request.Headers.Add(EndUserContextHeader, $"contextualLocation={Uri.EscapeDataString($"country={_ebay.CountryCode},zip={search.DeliveryPostcode}")}");
        }

        var response = await restClient.SendAsync<SearchResponse>(request, cancellationToken);
        var items = response.EnsureSuccess("Searching eBay listings").Value?.ItemSummaries ?? [];

        return [.. items.Select(ToSummary).OfType<ListingSummary>()];
    }

    private Uri BuildUrl(ListingSearch search)
    {
        var query = new Dictionary<string, string>
        {
            ["q"] = search.Keywords,
            ["filter"] = BuildFilter(search),
            ["sort"] = CheapestFirstSort,
            ["limit"] = search.Limit.ToString(CultureInfo.InvariantCulture)
        };

        if (!string.IsNullOrWhiteSpace(search.CategoryId))
        {
            query["category_ids"] = search.CategoryId;
        }

        var queryString = string.Join('&', query.Select(pair => $"{pair.Key}={Uri.EscapeDataString(pair.Value)}"));
        return restClient.ApiUrl($"{SearchPath}?{queryString}");
    }

    private string BuildFilter(ListingSearch search)
    {
        List<string> filters =
        [
            $"itemLocationCountry:{_ebay.CountryCode}",
            $"deliveryCountry:{_ebay.CountryCode}",
            "buyingOptions:{FIXED_PRICE}"
        ];

        if (!string.IsNullOrWhiteSpace(search.ConditionId))
        {
            filters.Add($"conditionIds:{{{search.ConditionId}}}");
        }

        return string.Join(',', filters);
    }

    private static ListingSummary? ToSummary(ItemSummary item)
    {
        if (item.Price is null || !TryParseAmount(item.Price.Value, out var price))
        {
            return null;
        }

        return new ListingSummary(
            item.Title ?? string.Empty,
            price,
            CheapestShipping(item.ShippingOptions, item.Price.Currency),
            item.Price.Currency ?? string.Empty,
            item.ItemWebUrl,
            item.Seller?.Username);
    }

    private static decimal? CheapestShipping(IReadOnlyList<ShippingOption>? options, string? currency)
    {
        var costs = (options ?? [])
            .Where(option => option.ShippingCost is { } cost && cost.Currency == currency)
            .Select(option => TryParseAmount(option.ShippingCost!.Value, out var cost) ? cost : (decimal?)null)
            .OfType<decimal>()
            .ToList();

        return costs.Count == 0 ? null : costs.Min();
    }

    private static bool TryParseAmount(string? value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);

    private sealed record SearchResponse(IReadOnlyList<ItemSummary>? ItemSummaries);

    private sealed record ItemSummary(string? Title, Amount? Price, IReadOnlyList<ShippingOption>? ShippingOptions, string? ItemWebUrl, SellerSummary? Seller);

    private sealed record Amount(string? Value, string? Currency);

    private sealed record ShippingOption(Amount? ShippingCost);

    private sealed record SellerSummary(string? Username);
}
