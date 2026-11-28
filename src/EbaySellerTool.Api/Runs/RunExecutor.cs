using System.Text.Json;
using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Cards;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Ebay.Auth;
using EbaySellerTool.Core.Ebay.Stores;
using EbaySellerTool.Core.Listing;
using EbaySellerTool.Core.Listing.DryRun;
using Microsoft.EntityFrameworkCore;

namespace EbaySellerTool.Api.Runs;

/// <summary>Carries out one queued run: validates the chosen cards again, lists them (or plans a dry run) and saves the results.</summary>
public sealed class RunExecutor(
    SellerToolDbContext db,
    BatchEvaluator evaluator,
    IListingService listingService,
    IDryRunPlanner dryRunPlanner,
    IStoreCategoryCatalog storeCategoryCatalog,
    RunProgressStore progressStore,
    TimeProvider timeProvider,
    ILogger<RunExecutor> logger)
{
    public async Task ExecuteAsync(QueuedRun queuedRun, CancellationToken cancellationToken)
    {
        var run = await db.ListingRuns.FirstOrDefaultAsync(candidate => candidate.Id == queuedRun.RunId, cancellationToken);

        // The batch, and with it the run, was deleted while the run was waiting.
        if (run is null)
        {
            return;
        }

        run.Status = RunStatus.Running;
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await ListCardsAsync(run, queuedRun.CardIds, cancellationToken);
            run.Status = RunStatus.Finished;
        }
        catch (EbayNotSignedInException exception)
        {
            run.Status = RunStatus.Failed;
            run.Error = exception.Message;
        }

        run.FinishedAt = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task ListCardsAsync(ListingRun run, IReadOnlyList<int> cardIds, CancellationToken cancellationToken)
    {
        if (!run.IsDryRun)
        {
            await TryRefreshStoreCategoriesAsync(cancellationToken);
        }

        var batchCards = await db.BatchCards.Where(card => card.BatchId == run.BatchId).ToListAsync(cancellationToken);
        var readAt = timeProvider.GetUtcNow();
        var evaluations = evaluator.Evaluate(batchCards);
        var chosenCards = batchCards.Where(card => cardIds.Contains(card.Id)).ToList();

        var listings = chosenCards.Select(card => evaluations[card.Id]).Where(IsListable).Select(evaluation => evaluation.Listing!).ToList();
        var invalidOutcomes = ListingOutcomes.ForInvalidRows(chosenCards.SelectMany(card => evaluations[card.Id].Errors));
        var outcomes = run.IsDryRun ? PlanDryRun(run, listings) : await ListOnEbayAsync(run, listings, cancellationToken);

        RunOutcomeRecorder.Record(run, chosenCards, [.. outcomes, .. invalidOutcomes], readAt);
    }

    private static bool IsListable(CardEvaluation evaluation) => evaluation.Errors.Count == 0 && evaluation.Listing is not null;

    private IEnumerable<ListingOutcome> PlanDryRun(ListingRun run, IReadOnlyList<CardListing> listings)
    {
        run.DryRunPlan = JsonSerializer.Serialize(dryRunPlanner.CreatePlan(listings), EbayJson.IndentedOptions);
        return ListingOutcomes.ForDryRun(listings);
    }

    private async Task<IEnumerable<ListingOutcome>> ListOnEbayAsync(ListingRun run, IReadOnlyList<CardListing> listings, CancellationToken cancellationToken)
    {
        if (listings.Count == 0)
        {
            return [];
        }

        var result = await listingService.ListAsync(listings, progressStore.ReporterFor(run.Id), cancellationToken);
        return result.Outcomes;
    }

    // Validation falls back to the last saved store categories, so a failed refresh doesn't stop the run. A sign-in
    // without the Stores scope also lands here; a missing sign-in still fails the run when listing starts.
    private async Task TryRefreshStoreCategoriesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await storeCategoryCatalog.RefreshAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is EbayApiException or EbayNotSignedInException)
        {
            logger.LogWarning("Couldn't refresh store categories ({Message}); using the last saved copy", exception.Message);
        }
    }
}
