using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Ebay;

namespace EbaySellerTool.Core.Listing;

public sealed class ListingService(IEnumerable<IListingStep> steps) : IListingService
{
    private const string FinishedStep = "Finished";

    private readonly IReadOnlyList<IListingStep> _steps = [.. steps];

    public async Task<ListingRunResult> ListAsync(
        IReadOnlyList<CardListing> listings, IProgress<ListingProgress>? progress, CancellationToken cancellationToken)
    {
        var jobs = listings.Select(listing => new ListingJob(listing)).ToList();
        var completedCards = 0;

        foreach (var batch in jobs.Chunk(EbayLimits.MaxBulkBatchSize))
        {
            await RunStepsAsync(batch, step => progress?.Report(new ListingProgress(completedCards, jobs.Count, step.Name)), cancellationToken);
            completedCards += batch.Length;
        }

        progress?.Report(new ListingProgress(completedCards, jobs.Count, FinishedStep));
        return new ListingRunResult(jobs.Select(job => job.ToOutcome()));
    }

    private async Task RunStepsAsync(IReadOnlyList<ListingJob> batch, Action<IListingStep> onStepStarting, CancellationToken cancellationToken)
    {
        foreach (var step in _steps)
        {
            var activeJobs = batch.Where(job => job.IsActive).ToList();

            if (activeJobs.Count == 0)
            {
                return;
            }

            onStepStarting(step);

            try
            {
                await step.ExecuteAsync(activeJobs, cancellationToken);
            }
            catch (EbayApiException exception)
            {
                activeJobs.ForEach(job => job.Fail(exception.Message));
            }
        }
    }
}
