using EbaySellerTool.Api.Data;
using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Runs;

public sealed record RunSummaryDto(
    int Id,
    int BatchId,
    string BatchName,
    EbayEnvironment Environment,
    bool IsDryRun,
    RunStatus Status,
    int CardCount,
    int Listed,
    int Revised,
    int Failed,
    int Invalid,
    int DryRun,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt);
