namespace EbaySellerTool.Api.Batches;

public sealed record BatchDetailsDto(int Id, string Name, DateTimeOffset UpdatedAt, IReadOnlyList<CardDto> Cards);
