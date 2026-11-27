namespace EbaySellerTool.Api.Batches;

/// <summary>Sets the given fields on every selected card; null fields are left unchanged.</summary>
public sealed record BulkCardUpdateRequest(
    IReadOnlyList<int> CardIds,
    string? Game,
    string? CardCondition,
    decimal? Price,
    int? Quantity,
    string? StoreCategory);
