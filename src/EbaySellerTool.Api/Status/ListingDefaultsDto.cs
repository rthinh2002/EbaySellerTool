namespace EbaySellerTool.Api.Status;

public sealed record ListingDefaultsDto(
    string CategoryId,
    string FulfillmentPolicyId,
    string PaymentPolicyId,
    string ReturnPolicyId,
    string MerchantLocationKey);
