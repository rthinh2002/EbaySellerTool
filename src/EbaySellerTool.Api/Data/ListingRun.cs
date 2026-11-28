using EbaySellerTool.Core.Configuration;

namespace EbaySellerTool.Api.Data;

/// <summary>One press of "List on eBay" (or a dry run) for a batch, with a result per card.</summary>
public sealed class ListingRun
{
    public int Id { get; set; }
    public int BatchId { get; set; }
    public Batch? Batch { get; set; }
    public EbayEnvironment Environment { get; set; }
    public bool IsDryRun { get; set; }
    public RunStatus Status { get; set; }

    /// <summary>Why the whole run failed (for example, not signed in). Per-card problems are on the items.</summary>
    public string? Error { get; set; }

    /// <summary>For dry runs, the eBay requests that would have been sent, as JSON.</summary>
    public string? DryRunPlan { get; set; }

    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public List<ListingRunItem> Items { get; set; } = [];

    public bool IsActive => Status is RunStatus.Queued or RunStatus.Running;
}
