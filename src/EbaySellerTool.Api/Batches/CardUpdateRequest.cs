namespace EbaySellerTool.Api.Batches;

public sealed record CardUpdateRequest(
    string? Sku,
    string? Title,
    string? Game,
    string? CardName,
    string? SetName,
    string? CardNumber,
    string? Rarity,
    string? Language,
    string? CardCondition,
    decimal? Price,
    int Quantity,
    string? StoreCategory,
    string? CategoryId,
    string? Description);
