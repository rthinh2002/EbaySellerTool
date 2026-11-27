using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Listing;
using Microsoft.EntityFrameworkCore;

namespace EbaySellerTool.Api.Runs;

public static class RunEndpoints
{
    private const int DefaultTake = 10;
    private const int MaxTake = 100;

    public static IEndpointRouteBuilder MapRunEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/runs", async (int? take, SellerToolDbContext db, CancellationToken token) =>
        {
            var runs = await db.ListingRuns
                .AsNoTracking()
                .OrderByDescending(run => run.StartedAt)
                .Take(Math.Clamp(take ?? DefaultTake, 1, MaxTake))
                .Select(run => new RunSummaryDto(
                    run.Id,
                    run.BatchId,
                    run.Batch!.Name,
                    run.Environment,
                    run.IsDryRun,
                    run.Items.Count(item => item.Status == ListingStatus.Listed),
                    run.Items.Count(item => item.Status == ListingStatus.Revised),
                    run.Items.Count(item => item.Status == ListingStatus.Failed),
                    run.Items.Count(item => item.Status == ListingStatus.Invalid),
                    run.StartedAt,
                    run.FinishedAt))
                .ToListAsync(token);

            return runs;
        });

        return routes;
    }
}
