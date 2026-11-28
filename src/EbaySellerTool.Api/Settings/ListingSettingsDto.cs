namespace EbaySellerTool.Api.Settings;

/// <param name="MissingSettings">Settings still to choose before live listing works.</param>
public sealed record ListingSettingsDto(
    string CategoryId,
    string FulfillmentPolicyId,
    string PaymentPolicyId,
    string ReturnPolicyId,
    string MerchantLocationKey,
    IReadOnlyList<string> MissingSettings);
