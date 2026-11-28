using EbaySellerTool.Api.Settings;
using EbaySellerTool.Core.Ebay.Account;
using EbaySellerTool.Core.Ebay.Inventory;

namespace EbaySellerTool.Tests.Api;

public class EbayAccountChoicesTests
{
    private readonly FakeAccountClient _accountClient = new();
    private readonly FakeLocationClient _locationClient = new();

    [Fact]
    public async Task LoadAsync_PoliciesAndLocations_LabelsEachChoice()
    {
        _accountClient.Policies = [new BusinessPolicy(BusinessPolicyType.Payment, "240620167025", "eBay Managed Payments")];
        _accountClient.Policies.Add(new BusinessPolicy(BusinessPolicyType.Return, "240620161025", "No Return Accepted (240620161025)"));

        var options = await LoadAsync();

        Assert.True(options.BusinessPoliciesEnabled);
        Assert.Equal(new ChoiceDto("240620167025", "eBay Managed Payments (240620167025)"), Assert.Single(options.PaymentPolicies));
        Assert.Equal("No Return Accepted (240620161025)", Assert.Single(options.ReturnPolicies).Label);
        Assert.Empty(options.FulfillmentPolicies);
        Assert.Equal(new ChoiceDto("home", "Home · Kurralta Park SA 5037"), Assert.Single(options.Locations));
    }

    [Fact]
    public async Task LoadAsync_BusinessPoliciesOff_ReportsItAndStillListsLocations()
    {
        _accountClient.PoliciesEnabled = false;

        var options = await LoadAsync();

        Assert.False(options.BusinessPoliciesEnabled);
        Assert.Empty(options.PaymentPolicies);
        Assert.Single(options.Locations);
    }

    private Task<EbayAccountOptionsDto> LoadAsync() =>
        new EbayAccountChoices(_accountClient, _locationClient).LoadAsync(CancellationToken.None);

    private sealed class FakeAccountClient : IEbayAccountClient
    {
        public List<BusinessPolicy> Policies { get; set; } = [];

        public bool PoliciesEnabled { get; set; } = true;

        public Task<IReadOnlyList<BusinessPolicy>> GetPoliciesAsync(BusinessPolicyType type, CancellationToken cancellationToken) =>
            PoliciesEnabled
                ? Task.FromResult<IReadOnlyList<BusinessPolicy>>([.. Policies.Where(policy => policy.Type == type)])
                : throw new BusinessPoliciesNotEnabledException();

        public Task OptInToBusinessPoliciesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BusinessPolicy> CreatePolicyAsync(BusinessPolicyType type, object policy, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeLocationClient : IEbayLocationClient
    {
        public Task<IReadOnlyList<InventoryLocation>> GetLocationsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<InventoryLocation>>([new InventoryLocation("home", "Home", "Kurralta Park", "SA", "5037", "AU")]);

        public Task CreateLocationAsync(InventoryLocation location, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
