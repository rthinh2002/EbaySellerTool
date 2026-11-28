using EbaySellerTool.Core.Ebay.Account;

namespace EbaySellerTool.Tests.Ebay;

public class BusinessPolicyTests
{
    [Fact]
    public void DisplayName_NameWithoutId_AppendsId()
    {
        var policy = new BusinessPolicy(BusinessPolicyType.Payment, "240620167025", "eBay Managed Payments");

        Assert.Equal("eBay Managed Payments (240620167025)", policy.DisplayName);
    }

    [Fact]
    public void DisplayName_NameAlreadyEndsWithId_KeepsName()
    {
        var policy = new BusinessPolicy(BusinessPolicyType.Return, "240620161025", "No Return Accepted (240620161025)");

        Assert.Equal("No Return Accepted (240620161025)", policy.DisplayName);
    }
}
