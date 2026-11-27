namespace EbaySellerTool.Api.Batches;

public sealed record BatchSummaryDto(int Id, string Name, int CardCount, int Ready, int NeedsAttention, int Listed, DateTimeOffset UpdatedAt);
