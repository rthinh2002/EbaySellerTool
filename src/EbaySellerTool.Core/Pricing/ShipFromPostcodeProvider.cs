using System.Collections.Concurrent;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Inventory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Core.Pricing;

/// <summary>
/// Quotes postage to the seller's own ship-from postcode, a fair stand-in for a typical domestic buyer. Read once per
/// location from eBay. Without it, searches still work but listings with calculated postage drop out.
/// </summary>
public sealed class ShipFromPostcodeProvider(
    IEbayLocationClient locationClient,
    IOptionsMonitor<ListingDefaultsOptions> listingDefaults,
    ILogger<ShipFromPostcodeProvider> logger) : IDeliveryPostcodeProvider
{
    private readonly ConcurrentDictionary<string, string?> _postcodesByLocationKey = new();

    public async Task<string?> GetPostcodeAsync(CancellationToken cancellationToken)
    {
        var locationKey = listingDefaults.CurrentValue.MerchantLocationKey;

        if (string.IsNullOrWhiteSpace(locationKey))
        {
            return null;
        }

        if (_postcodesByLocationKey.TryGetValue(locationKey, out var cached))
        {
            return cached;
        }

        var postcode = await LookUpAsync(locationKey, cancellationToken);
        _postcodesByLocationKey[locationKey] = postcode;
        return postcode;
    }

    private async Task<string?> LookUpAsync(string locationKey, CancellationToken cancellationToken)
    {
        try
        {
            var locations = await locationClient.GetLocationsAsync(cancellationToken);
            var postcode = locations.FirstOrDefault(location => location.MerchantLocationKey == locationKey)?.PostalCode;
            return string.IsNullOrWhiteSpace(postcode) ? null : postcode;
        }
        catch (Exception exception) when (exception is EbayApiException or EbayNotSignedInException)
        {
            logger.LogWarning("Couldn't read the postcode of location {LocationKey} ({Message}); searching without it", locationKey, exception.Message);
            return null;
        }
    }
}
