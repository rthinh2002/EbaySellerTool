namespace EbaySellerTool.Api.Settings;

/// <summary>Blank values fall back to appsettings or the CLI's setup file.</summary>
public sealed record ListingSettingsRequest(
    string? CategoryId,
    string? FulfillmentPolicyId,
    string? PaymentPolicyId,
    string? ReturnPolicyId,
    string? MerchantLocationKey);
