using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;
using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Api.Runs;

/// <param name="Progress">Live progress while the run is going; null before it starts and after it ends.</param>
/// <param name="HasDryRunPlan">Whether GET /runs/{id}/dry-run-plan has the eBay requests for this run.</param>
public sealed record RunDetailsDto(
    int Id,
    int BatchId,
    string BatchName,
    EbayEnvironment Environment,
    bool IsDryRun,
    RunStatus Status,
    string? Error,
    ListingProgress? Progress,
    bool HasDryRunPlan,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    IReadOnlyList<RunItemDto> Items);
