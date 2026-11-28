using EbaySellerTool.Api.Batches;
using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Ebay;
using EbaySellerTool.Core.Listing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EbaySellerTool.Api.Runs;

public sealed class RunService(
    SellerToolDbContext db,
    BatchEvaluator evaluator,
    LiveListingReadiness liveListingReadiness,
    RunQueue queue,
    RunProgressStore progressStore,
    IOptions<EbayOptions> ebayOptions,
    TimeProvider timeProvider)
{
    private const string RunInProgressMessage = "This batch already has a listing run in progress. Wait for it to finish.";
    private const string NoCardsMessage = "None of these cards are ready to list. Fix the cards that need attention first.";

    private readonly EbayOptions _ebay = ebayOptions.Value;

    public async Task<RunStartResult> StartAsync(int batchId, StartRunRequest request, CancellationToken cancellationToken)
    {
        var batch = await db.Batches.Include(batch => batch.Cards).AsNoTracking()
            .FirstOrDefaultAsync(batch => batch.Id == batchId, cancellationToken);

        if (batch is null)
        {
            return RunStartResult.BatchNotFound;
        }

        if (await FindStartProblemAsync(batch, request, cancellationToken) is { } problem)
        {
            return RunStartResult.Rejected(problem);
        }

        var chosenCards = RunCardSelector.Select(batch.Cards, evaluator.Evaluate(batch.Cards), request.CardIds);

        if (chosenCards.Count == 0)
        {
            return RunStartResult.Rejected(NoCardsMessage);
        }

        var run = await CreateRunAsync(batchId, request.IsDryRun, cancellationToken);
        await queue.EnqueueAsync(new QueuedRun(run.Id, [.. chosenCards.Select(card => card.Id)]), cancellationToken);

        return RunStartResult.Started(ToDetails(run, batch.Name, hasDryRunPlan: false, items: []));
    }

    public async Task<IReadOnlyList<RunSummaryDto>> ListAsync(int take, CancellationToken cancellationToken) =>
        await db.ListingRuns
            .AsNoTracking()
            .OrderByDescending(run => run.StartedAt)
            .Take(take)
            .Select(run => new RunSummaryDto(
                run.Id,
                run.BatchId,
                run.Batch!.Name,
                run.Environment,
                run.IsDryRun,
                run.Status,
                run.Items.Count,
                run.Items.Count(item => item.Status == ListingStatus.Listed),
                run.Items.Count(item => item.Status == ListingStatus.Revised),
                run.Items.Count(item => item.Status == ListingStatus.Failed),
                run.Items.Count(item => item.Status == ListingStatus.Invalid),
                run.Items.Count(item => item.Status == ListingStatus.DryRun),
                run.StartedAt,
                run.FinishedAt))
            .ToListAsync(cancellationToken);

    public async Task<RunDetailsDto?> GetAsync(int runId, CancellationToken cancellationToken)
    {
        // Projected so the dry-run plan, which can be large, isn't loaded on every poll.
        var row = await db.ListingRuns
            .AsNoTracking()
            .Where(run => run.Id == runId)
            .Select(run => new
            {
                Run = new ListingRun
                {
                    Id = run.Id,
                    BatchId = run.BatchId,
                    Environment = run.Environment,
                    IsDryRun = run.IsDryRun,
                    Status = run.Status,
                    Error = run.Error,
                    StartedAt = run.StartedAt,
                    FinishedAt = run.FinishedAt
                },
                BatchName = run.Batch!.Name,
                HasDryRunPlan = run.DryRunPlan != null,
                Items = run.Items.OrderBy(item => item.Id).ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : ToDetails(row.Run, row.BatchName, row.HasDryRunPlan, row.Items);
    }

    public Task<string?> GetDryRunPlanAsync(int runId, CancellationToken cancellationToken) =>
        db.ListingRuns.Where(run => run.Id == runId).Select(run => run.DryRunPlan).FirstOrDefaultAsync(cancellationToken);

    private async Task<string?> FindStartProblemAsync(Batch batch, StartRunRequest request, CancellationToken cancellationToken)
    {
        var hasActiveRun = await db.ListingRuns.AnyAsync(
            run => run.BatchId == batch.Id && (run.Status == RunStatus.Queued || run.Status == RunStatus.Running),
            cancellationToken);

        if (hasActiveRun)
        {
            return RunInProgressMessage;
        }

        return request.IsDryRun ? null : await liveListingReadiness.FindProblemAsync(cancellationToken);
    }

    private async Task<ListingRun> CreateRunAsync(int batchId, bool isDryRun, CancellationToken cancellationToken)
    {
        var run = new ListingRun
        {
            BatchId = batchId,
            Environment = _ebay.Environment,
            IsDryRun = isDryRun,
            Status = RunStatus.Queued,
            StartedAt = timeProvider.GetUtcNow()
        };

        db.ListingRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        return run;
    }

    private RunDetailsDto ToDetails(ListingRun run, string batchName, bool hasDryRunPlan, IReadOnlyList<ListingRunItem> items) => new(
        run.Id,
        run.BatchId,
        batchName,
        run.Environment,
        run.IsDryRun,
        run.Status,
        run.Error,
        run.IsActive ? progressStore.Find(run.Id) : null,
        hasDryRunPlan,
        run.StartedAt,
        run.FinishedAt,
        [.. items.Select(item => ToItem(item, run.Environment))]);

    private RunItemDto ToItem(ListingRunItem item, EbayEnvironment environment) => new(
        item.Id,
        item.BatchCardId,
        item.Sku,
        item.Title,
        item.Status,
        item.ListingId,
        item.ListingId is null ? null : EbayListingUrls.ForListing(item.ListingId, environment, _ebay.MarketplaceId),
        item.OfferId,
        SplitMessages(item.Errors),
        SplitMessages(item.Warnings));

    private static IReadOnlyList<string> SplitMessages(string? messages) =>
        messages?.Split(ListingRunItem.MessageSeparator, StringSplitOptions.RemoveEmptyEntries) ?? [];
}
