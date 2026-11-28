using EbaySellerTool.Core.Ebay.Account;
using EbaySellerTool.Core.Ebay.Inventory;

namespace EbaySellerTool.Api.Settings;

/// <summary>Loads the business policies and inventory locations the seller can choose for their listings.</summary>
public sealed class EbayAccountChoices(IEbayAccountClient accountClient, IEbayLocationClient locationClient)
{
    public async Task<EbayAccountOptionsDto> LoadAsync(CancellationToken cancellationToken)
    {
        var locations = (await locationClient.GetLocationsAsync(cancellationToken)).Select(ToChoice).ToList();

        try
        {
            return new EbayAccountOptionsDto(
                BusinessPoliciesEnabled: true,
                await LoadPoliciesAsync(BusinessPolicyType.Fulfillment, cancellationToken),
                await LoadPoliciesAsync(BusinessPolicyType.Payment, cancellationToken),
                await LoadPoliciesAsync(BusinessPolicyType.Return, cancellationToken),
                locations);
        }
        catch (BusinessPoliciesNotEnabledException)
        {
            return new EbayAccountOptionsDto(BusinessPoliciesEnabled: false, [], [], [], locations);
        }
    }

    private async Task<IReadOnlyList<ChoiceDto>> LoadPoliciesAsync(BusinessPolicyType type, CancellationToken cancellationToken) =>
        [.. (await accountClient.GetPoliciesAsync(type, cancellationToken)).Select(ToChoice)];

    // Policies eBay created automatically already end with their ID, e.g. "No Return Accepted (240620161025)".
    private static ChoiceDto ToChoice(BusinessPolicy policy) =>
        new(policy.Id, policy.Name.Contains(policy.Id, StringComparison.Ordinal) ? policy.Name : $"{policy.Name} ({policy.Id})");

    private static ChoiceDto ToChoice(InventoryLocation location) =>
        new(location.MerchantLocationKey, $"{location.Name} · {location.City} {location.StateOrProvince} {location.PostalCode}".Trim());
}
