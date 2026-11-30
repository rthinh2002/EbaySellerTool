namespace EbaySellerTool.Core.Ebay.Browse;

/// <summary>eBay Browse API: what other sellers have listed. Uses an application token, so no seller sign-in is needed.</summary>
public interface IEbayBrowseClient
{
    /// <exception cref="EbayApiException">eBay refused or failed the search.</exception>
    Task<IReadOnlyList<ListingSummary>> SearchAsync(ListingSearch search, CancellationToken cancellationToken);
}
