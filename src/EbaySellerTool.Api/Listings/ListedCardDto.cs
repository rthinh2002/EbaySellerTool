using EbaySellerTool.Api.Batches;

namespace EbaySellerTool.Api.Listings;

/// <param name="HasUnsentChanges">The card was edited after it was last sent to eBay.</param>
/// <param name="Errors">Problems that stop the changes from being sent.</param>
public sealed record ListedCardDto(
    int CardId,
    int BatchId,
    string BatchName,
    string? Sku,
    string? Title,
    decimal? Price,
    int Quantity,
    string ListingId,
    string? ListingUrl,
    DateTimeOffset? ListedAt,
    bool HasUnsentChanges,
    IReadOnlyList<CardErrorDto> Errors);
