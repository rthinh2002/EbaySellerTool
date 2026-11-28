using EbaySellerTool.Core.Cards;

namespace EbaySellerTool.Core.Listing;

public interface IListingService
{
    Task<ListingRunResult> ListAsync(IReadOnlyList<CardListing> listings, CancellationToken cancellationToken) =>
        ListAsync(listings, progress: null, cancellationToken);

    /// <param name="progress">Told which step is running and how many cards are done; optional.</param>
    Task<ListingRunResult> ListAsync(
        IReadOnlyList<CardListing> listings, IProgress<ListingProgress>? progress, CancellationToken cancellationToken);
}
