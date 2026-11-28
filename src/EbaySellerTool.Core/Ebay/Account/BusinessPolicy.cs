namespace EbaySellerTool.Core.Ebay.Account;

public sealed record BusinessPolicy(BusinessPolicyType Type, string Id, string Name)
{
    // Policies eBay created automatically already end with their ID, e.g. "No Return Accepted (240620161025)".
    public string DisplayName => Name.Contains(Id, StringComparison.Ordinal) ? Name : $"{Name} ({Id})";
}
