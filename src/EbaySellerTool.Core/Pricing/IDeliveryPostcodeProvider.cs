namespace EbaySellerTool.Core.Pricing;

public interface IDeliveryPostcodeProvider
{
    /// <summary>The postcode searches quote postage to, or null when it isn't known.</summary>
    Task<string?> GetPostcodeAsync(CancellationToken cancellationToken);
}
