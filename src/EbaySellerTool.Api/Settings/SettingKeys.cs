using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Settings;

/// <summary>The settings the app can change. Anything else still comes from appsettings.json or user-secrets.</summary>
public static class SettingKeys
{
    public static readonly SettingKey CategoryId = ListingDefault(nameof(ListingDefaultsOptions.CategoryId), isPerEnvironment: false);
    public static readonly SettingKey FulfillmentPolicyId = ListingDefault(nameof(ListingDefaultsOptions.FulfillmentPolicyId), isPerEnvironment: true);
    public static readonly SettingKey PaymentPolicyId = ListingDefault(nameof(ListingDefaultsOptions.PaymentPolicyId), isPerEnvironment: true);
    public static readonly SettingKey ReturnPolicyId = ListingDefault(nameof(ListingDefaultsOptions.ReturnPolicyId), isPerEnvironment: true);
    public static readonly SettingKey MerchantLocationKey = ListingDefault(nameof(ListingDefaultsOptions.MerchantLocationKey), isPerEnvironment: true);
    public static readonly SettingKey DescriptionTemplate = ListingDefault(nameof(ListingDefaultsOptions.DescriptionTemplate), isPerEnvironment: false);

    public static readonly SettingKey CardReadingApiKey =
        new($"{CardRecognitionOptions.SectionName}:{nameof(CardRecognitionOptions.ApiKey)}", IsPerEnvironment: false, IsSecret: true);

    private static SettingKey ListingDefault(string name, bool isPerEnvironment) =>
        new($"{ListingDefaultsOptions.SectionName}:{name}", isPerEnvironment);
}
