using EbaySellerTool.Api.Status;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Descriptions;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Stores;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Settings;

/// <summary>The settings in effect, wherever each one comes from (the app, appsettings, user-secrets or the CLI's setup file).</summary>
public sealed class SettingsQuery(
    IOptions<EbayOptions> ebayOptions,
    IOptionsMonitor<ListingDefaultsOptions> listingDefaults,
    IOptionsMonitor<CardRecognitionOptions> cardRecognition,
    IEbaySignInService signInService,
    SignInStatusReader signInReader,
    IStoreCategoryCache storeCategoryCache,
    AppSettingsStore settingsStore)
{
    public async Task<SettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        var ebay = ebayOptions.Value;
        var signIn = await signInReader.ReadAsync(cancellationToken);

        return new SettingsDto(
            ebay.Environment,
            ebay.MarketplaceId,
            new EbaySignInDto(signInService.GetMissingAppSettings(), signIn.IsSignedIn, signIn.ExpiresAt),
            GetListingSettings(),
            GetDescriptionTemplate(),
            await GetCardReadingAsync(cancellationToken),
            [.. (storeCategoryCache.Load() ?? []).Select(category => category.Path)]);
    }

    private ListingSettingsDto GetListingSettings()
    {
        var defaults = listingDefaults.CurrentValue;

        return new ListingSettingsDto(
            defaults.CategoryId,
            defaults.FulfillmentPolicyId,
            defaults.PaymentPolicyId,
            defaults.ReturnPolicyId,
            defaults.MerchantLocationKey,
            defaults.GetMissingRequiredSettings());
    }

    private DescriptionTemplateDto GetDescriptionTemplate()
    {
        var defaults = listingDefaults.CurrentValue;
        var source = !string.IsNullOrWhiteSpace(defaults.DescriptionTemplate) ? DescriptionTemplateSource.App
            : !string.IsNullOrWhiteSpace(defaults.DescriptionTemplatePath) ? DescriptionTemplateSource.File
            : DescriptionTemplateSource.Default;

        return new DescriptionTemplateDto(DescriptionTemplates.Resolve(defaults), source, DescriptionTemplates.Placeholders);
    }

    private async Task<CardReadingSettingsDto> GetCardReadingAsync(CancellationToken cancellationToken)
    {
        var options = cardRecognition.CurrentValue;
        return new CardReadingSettingsDto(options.HasApiKey, await FindKeySourceAsync(options, cancellationToken), options.Model);
    }

    private async Task<ApiKeySource> FindKeySourceAsync(CardRecognitionOptions options, CancellationToken cancellationToken)
    {
        if (await settingsStore.IsSavedAsync(SettingKeys.CardReadingApiKey, cancellationToken))
        {
            return ApiKeySource.App;
        }

        if (!string.IsNullOrWhiteSpace(options.ApiKey))
        {
            return ApiKeySource.UserSecrets;
        }

        return options.HasApiKey ? ApiKeySource.EnvironmentVariable : ApiKeySource.None;
    }
}
