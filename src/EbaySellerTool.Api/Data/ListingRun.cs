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
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public List<ListingRunItem> Items { get; set; } = [];
}
