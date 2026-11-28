using System.Linq.Expressions;
using EbaySellerTool.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace EbaySellerTool.Api.Runs;

/// <summary>Takes queued runs one at a time, so eBay calls from different runs never overlap.</summary>
public sealed class RunWorker(
    RunQueue queue,
    RunProgressStore progressStore,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<RunWorker> logger) : BackgroundService
{
    private const string InterruptedMessage = "The app stopped before this run finished. Start it again to finish the remaining cards.";

    // Runs created before this moment belong to an earlier start of the app; nothing will ever pick them up.
    private readonly DateTimeOffset _startedAt = timeProvider.GetUtcNow();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await FailInterruptedRunsAsync(stoppingToken);

        await foreach (var queuedRun in queue.ReadAllAsync(stoppingToken))
        {
            await ExecuteSafelyAsync(queuedRun, stoppingToken);
        }
    }

    private async Task ExecuteSafelyAsync(QueuedRun queuedRun, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            await scope.ServiceProvider.GetRequiredService<RunExecutor>().ExecuteAsync(queuedRun, stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Listing run {RunId} failed", queuedRun.RunId);
            await MarkFailedAsync(run => run.Id == queuedRun.RunId, $"Unexpected error: {exception.Message}", stoppingToken);
        }
        finally
        {
            progressStore.Remove(queuedRun.RunId);
        }
    }

    private Task FailInterruptedRunsAsync(CancellationToken stoppingToken) =>
        MarkFailedAsync(
            run => (run.Status == RunStatus.Queued || run.Status == RunStatus.Running) && run.StartedAt < _startedAt,
            InterruptedMessage,
            stoppingToken);

    private async Task MarkFailedAsync(Expression<Func<ListingRun, bool>> runFilter, string error, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<SellerToolDbContext>();
            var finishedAt = timeProvider.GetUtcNow();

            await db.ListingRuns.Where(runFilter).ExecuteUpdateAsync(setters => setters
                .SetProperty(run => run.Status, RunStatus.Failed)
                .SetProperty(run => run.Error, error)
                .SetProperty(run => run.FinishedAt, finishedAt), stoppingToken);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Couldn't mark listing runs as failed");
        }
    }
}
