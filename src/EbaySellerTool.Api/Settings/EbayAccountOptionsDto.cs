namespace EbaySellerTool.Api.Settings;

/// <summary>What the seller can choose from on eBay. Policy lists are empty while business policies are off.</summary>
public sealed record EbayAccountOptionsDto(
    bool BusinessPoliciesEnabled,
    IReadOnlyList<ChoiceDto> FulfillmentPolicies,
    IReadOnlyList<ChoiceDto> PaymentPolicies,
    IReadOnlyList<ChoiceDto> ReturnPolicies,
    IReadOnlyList<ChoiceDto> Locations);
