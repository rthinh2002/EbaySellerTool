using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Stores;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Status;

public static class StatusEndpoints
{
    public static IEndpointRouteBuilder MapStatusEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/status", GetStatusAsync);

        routes.MapGet("/store-categories", (IStoreCategoryCache cache) =>
            (cache.Load() ?? []).Select(category => category.Path));

        return routes;
    }

    private static async Task<StatusDto> GetStatusAsync(
        IOptions<EbayOptions> ebayOptions,
        IOptions<ListingDefaultsOptions> listingDefaults,
        IOptions<CardRecognitionOptions> recognitionOptions,
        ITokenStore tokenStore,
        IStoreCategoryCache storeCategoryCache,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var ebay = ebayOptions.Value;
        var defaults = listingDefaults.Value;
        var token = await tokenStore.LoadAsync(ebay.Environment, cancellationToken);
        var isSignedIn = token is not null && token.RefreshTokenExpiresAt > timeProvider.GetUtcNow();

        return new StatusDto(
            ebay.Environment,
            ebay.MarketplaceId,
            ebay.Currency,
            isSignedIn,
            token?.RefreshTokenExpiresAt,
            defaults.GetMissingRequiredSettings(),
            new ListingDefaultsDto(defaults.CategoryId, defaults.FulfillmentPolicyId, defaults.PaymentPolicyId, defaults.ReturnPolicyId, defaults.MerchantLocationKey),
            recognitionOptions.Value.HasApiKey,
            recognitionOptions.Value.Model,
            storeCategoryCache.Load()?.Count ?? 0);
    }
}
