using EbaySellerTool.Core.Listing;

namespace EbaySellerTool.Api.Runs;

public sealed record RunItemDto(
    int Id,
    int? CardId,
    string? Sku,
    string? Title,
    ListingStatus Status,
    string? ListingId,
    string? ListingUrl,
    string? OfferId,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);
