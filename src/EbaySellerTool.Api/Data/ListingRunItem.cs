using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Api.Data;

/// <summary>What happened to one card in a listing run; a database copy of Core's ListingOutcome.</summary>
public sealed class ListingRunItem
{
    public const char MessageSeparator = '\n';

    public int Id { get; set; }
    public int ListingRunId { get; set; }
    public int? BatchCardId { get; set; }
    public string? Sku { get; set; }
    public string? Title { get; set; }
    public ListingStatus Status { get; set; }
    public string? ListingId { get; set; }
    public string? OfferId { get; set; }
    public string? Errors { get; set; }
    public string? Warnings { get; set; }
}
