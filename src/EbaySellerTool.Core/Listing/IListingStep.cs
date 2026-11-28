namespace EbaySellerTool.Core.Listing;

/// <summary>One stage of the listing pipeline, run on a batch of still-active jobs.</summary>
public interface IListingStep
{
    /// <summary>What the step does, shown as progress, e.g. "Uploading images".</summary>
    string Name { get; }

    Task ExecuteAsync(IReadOnlyList<ListingJob> jobs, CancellationToken cancellationToken);
}
