using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Runs;

public sealed record RunSummaryDto(
    int Id,
    int BatchId,
    string BatchName,
    EbayEnvironment Environment,
    bool IsDryRun,
    int Listed,
    int Revised,
    int Failed,
    int Invalid,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt);
